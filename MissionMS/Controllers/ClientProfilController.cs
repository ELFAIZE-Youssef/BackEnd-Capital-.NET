using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MissionMS.Data;
using MissionMS.Models;
using System.Data;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace MissionMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ClientProfilController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        public ClientProfilController(ApplicationDbContext context, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }
        private string? GetJsonStringValue(JsonElement? json, string key)
        {
            if (json == null) return null;

            foreach (var prop in json.Value.EnumerateObject())
            {
                if (string.Equals(prop.Name, key, StringComparison.OrdinalIgnoreCase) &&
                    prop.Value.ValueKind == JsonValueKind.String)
                {
                    return prop.Value.GetString();
                }
            }

            return null;
        }


        // GET: api/ClientProfil
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var results = new List<object>();

            const string sql = @"
SELECT 
    cp.id AS IdAffectation,
    c.id AS ClientId,
    c.DonneesJson AS DonnesClient,
    p.id AS ProfilId,
    p.DonneesJson AS DonnesProfil,
    cp.DateDebut,
    cp.DateFin
FROM dbo.ClientProfils cp
INNER JOIN dbo.Clients c ON c.id = cp.ClientId
INNER JOIN dbo.Profils p ON p.id = cp.ProfilId
";

            await using (var command = _context.Database.GetDbConnection().CreateCommand())
            {
                command.CommandText = sql;
                command.CommandType = CommandType.Text;

                if (command.Connection.State != ConnectionState.Open)
                    await _context.Database.OpenConnectionAsync();

                await using (var reader = await command.ExecuteReaderAsync(CommandBehavior.CloseConnection))
                {
                    while (await reader.ReadAsync())
                    {
                        var donnesClientJson = reader["DonnesClient"]?.ToString();
                        var donnesProfilJson = reader["DonnesProfil"]?.ToString();

                        JsonElement? client = null;
                        JsonElement? profil = null;

                        if (!string.IsNullOrWhiteSpace(donnesClientJson))
                        {
                            try { client = JsonSerializer.Deserialize<JsonElement>(donnesClientJson); } catch { /* ignore */ }
                        }
                        if (!string.IsNullOrWhiteSpace(donnesProfilJson))
                        {
                            try { profil = JsonSerializer.Deserialize<JsonElement>(donnesProfilJson); } catch { /* ignore */ }
                        }

                        var item = new
                        {
                            IdAffectation = reader["IdAffectation"] != DBNull.Value ? Convert.ToInt32(reader["IdAffectation"]) : (int?)null,
                            ClientId = reader["ClientId"] != DBNull.Value ? Convert.ToInt32(reader["ClientId"]) : (int?)null,
                            ProfilId = reader["ProfilId"] != DBNull.Value ? Convert.ToInt32(reader["ProfilId"]) : (int?)null,

                            Denomination = GetJsonStringValue(client, "Denomination"),
                            Nom = GetJsonStringValue(profil, "nom"),
                            Prenom = GetJsonStringValue(profil, "prenom"),

                            DateDebut = reader["DateDebut"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateDebut"]) : null,
                            DateFin = reader["DateFin"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["DateFin"]) : null
                        };

                        results.Add(item);
                    }
                }
            }
            return Ok(results);
        }
        // GET: api/ClientProfil/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ClientProfil>> GetById(int id)
        {
            var item = await _context.ClientProfils.FindAsync(id);
            if (item == null)
                return NotFound();

            return item;
        }

        // POST: api/ClientProfil
        [HttpPost]
        public async Task<ActionResult<ClientProfil>> Create(ClientProfil model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            await _context.ClientProfils.AddAsync(model);
            await _context.SaveChangesAsync();

            // 📌 Envoi automatique vers CraMicroService
            if (model.DateFin.HasValue)
            {
                int dureeEnJours = (int)(model.DateFin.Value - model.DateDebut).TotalDays + 1;

                var cratRequest = new
                {
                    dateDebut = model.DateDebut,
                    dureeEnJours = dureeEnJours,
                    affectationId = model.Id
                };
                Console.WriteLine("Contenu de cratRequest :");
                Console.WriteLine(JsonSerializer.Serialize(cratRequest, new JsonSerializerOptions { WriteIndented = true }));

                var httpClient = _httpClientFactory.CreateClient();
                var json = JsonSerializer.Serialize(cratRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    var response = await httpClient.PostAsync("https://localhost:9443/api/crat/generate", content);
                    if (!response.IsSuccessStatusCode)
                    {
                        // Tu peux logguer ou gérer l'erreur ici
                        Console.WriteLine($"Erreur lors de l'appel à CraMicroService : {response.StatusCode}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erreur HTTP vers CraMicroService : {ex.Message}");
                }
            }

            return CreatedAtAction(nameof(GetById), new { id = model.Id }, model);
        }

        // PUT: api/ClientProfil/5
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, ClientProfil model)
        {
            if (id != model.Id)
                return BadRequest("L'ID dans l'URL ne correspond pas à l'ID du modèle.");

            var existing = await _context.ClientProfils.FindAsync(id);
            if (existing == null)
                return NotFound();

            _context.Entry(existing).CurrentValues.SetValues(model);
            await _context.SaveChangesAsync();

            // 📌 Supprimer les anciens CRATs de l'affectation via SQL brut
            if (model.DateFin.HasValue)
            {
                int dureeEnJours = (int)(model.DateFin.Value - model.DateDebut).TotalDays + 1;

                // 🔥 Requête brute SQL pour supprimer les Crats liés à l'affectation
                await _context.Database.ExecuteSqlRawAsync(
                    "DELETE FROM Crats WHERE AffectationId = {0}", model.Id);

                // 📤 Construction du payload
                var cratRequest = new
                {
                    dateDebut = model.DateDebut,
                    dureeEnJours = dureeEnJours,
                    affectationId = model.Id
                };

                var httpClient = _httpClientFactory.CreateClient();
                var json = JsonSerializer.Serialize(cratRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    var response = await httpClient.PostAsync("https://localhost:9443/api/crat/generate", content);

                    if (!response.IsSuccessStatusCode)
                    {
                        Console.WriteLine($"Erreur appel vers CraMicroService : {response.StatusCode}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Erreur réseau vers CraMicroService : {ex.Message}");
                }
            }

            return NoContent(); // 204
        }


        // DELETE: api/ClientProfil/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var entity = await _context.ClientProfils.FindAsync(id);
            if (entity == null)
                return NotFound();

            _context.ClientProfils.Remove(entity);
            await _context.SaveChangesAsync();
            await _context.Database.ExecuteSqlRawAsync(
                    "DELETE FROM Crats WHERE AffectationId = {0}", id);

            return NoContent(); // 204
        }

        [HttpGet("currentEmploi")]
        public async Task<IActionResult> GetCurrentEmplois(int id)
        {
            var results = new List<object>();

            var sql = @"
SELECT 
    cp.Id,
    JSON_VALUE(c.DonneesJson, '$.Denomination') AS Denomination
FROM ClientProfils cp
INNER JOIN Profils p   ON cp.ProfilId = p.Id
INNER JOIN Clients c   ON cp.ClientId = c.Id
WHERE 
    p.Id = @ProfilId
    AND (
        -- encore en cours
        cp.DateFin IS NULL
        OR cp.DateFin >= CAST(GETDATE() AS DATE)
        -- OU bien terminée mais il reste des CRAs non signés
        OR EXISTS (
            SELECT 1
            FROM Crats cr
            WHERE cr.AffectationId = cp.Id
              AND cr.EstSigner = 0
        )
    );";

            using var connection = new SqlConnection(_context.Database.GetDbConnection().ConnectionString);
            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@ProfilId", id);

            await connection.OpenAsync();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                results.Add(new
                {
                    Id = reader.GetInt32(0),
                    Denomination = reader.IsDBNull(1) ? null : reader.GetString(1)
                });
            }

            return Ok(results);
        }

    }
}
