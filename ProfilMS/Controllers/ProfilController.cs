using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using ProfilMS.Data;
using ProfilMS.Models;
using System.Text;
using System.Text.Json;
using Newtonsoft.Json.Linq;
using ProfilMS.Services;
using System.Reflection.PortableExecutable;

using Swashbuckle.AspNetCore.Annotations;

namespace ProfilMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProfilController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        private readonly ProfileMatchingService _matching;

        public ProfilController(ApplicationDbContext context, ProfileMatchingService matching)
        {
            _context = context;
            _matching = matching;
        }

        // GET: api/profil
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Profil>>> GetProfils()
        {
            return await _context.Profils.ToListAsync();
        }

        // GET: api/profil/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Profil>> GetProfil(int id)
        {
            var profil = await _context.Profils.FindAsync(id);
            if (profil == null)
                return NotFound();

            return profil;
        }

        [HttpPost]
        public async Task<ActionResult<Profil>> PostProfil([FromBody] Profil profil)
        {
            try
            {
                var root = profil.DonneesJson?.RootElement;
                if (root == null ||
                    !root.Value.TryGetProperty("nom", out var nomProp) ||
                    !root.Value.TryGetProperty("prenom", out var prenomProp) ||
                    !root.Value.TryGetProperty("email", out var emailProp))
                {
                    return BadRequest("Les champs 'nom', 'prenom' et 'email' sont requis dans DonneesJson.");
                }

                string nom = nomProp.GetString()?.Trim() ?? "";
                string prenom = prenomProp.GetString()?.Trim() ?? "";
                string email = emailProp.GetString()?.Trim() ?? "";

                if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom) || string.IsNullOrWhiteSpace(email))
                {
                    return BadRequest("Les champs 'nom', 'prenom' et 'email' ne doivent pas être vides.");
                }

                // Concatène prénom et nom (dans cet ordre, avec un espace entre les deux)
                string nomComplet = $"{prenom} {nom}";

                var userPayload = new
                {
                    email = email,
                    password = "SuperSecure123!",
                    role = "prestataire",
                    name = nomComplet,
                    token = (string)null
                };
                Console.WriteLine("Contenu de userPayload :");
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(userPayload, new JsonSerializerOptions { WriteIndented = true }));

                var json = JsonConvert.SerializeObject(userPayload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                using var httpClient = new HttpClient();

                var response = await httpClient.PostAsync("https://localhost:7039/api/UserManagement", content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return StatusCode((int)response.StatusCode, $"Erreur lors de la création de l'utilisateur : {responseBody}");
                }

                var userResponse = JObject.Parse(responseBody);
                int userId = userResponse.Value<int>("id");

                profil.UserId = userId;

                _context.Profils.Add(profil);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetProfil), new { id = profil.Id }, profil);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur serveur : {ex.Message}");
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutProfil(int id, [FromBody] Profil updatedProfil)
        {
            var existingProfil = await _context.Profils.FindAsync(id);
            if (existingProfil == null)
                return NotFound();

            // ✅ Mise à jour uniquement des champs modifiables
            existingProfil.DonneesJson = updatedProfil.DonneesJson;
            existingProfil.IdFournisseur = updatedProfil.IdFournisseur;

            await _context.SaveChangesAsync();
            return NoContent();
        }




        // DELETE: api/profil/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProfil(int id)
        {
            var profil = await _context.Profils.FindAsync(id);
            if (profil == null)
                return NotFound();

            _context.Profils.Remove(profil);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpPost("default")]
        public async Task<ActionResult<Profil>> PostDefaultProfil([FromBody] Profil profil)
        {
            _context.Profils.Add(profil);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProfil), new { id = profil.Id }, profil);
        }
        [HttpGet("by-user/{idUser}")]
        public async Task<ActionResult<int?>> GetProfilIdByUser(int idUser)
        {
            var profilId = await _context.Profils
                                         .Where(p => p.UserId == idUser)
                                         .Select(p => (int?)p.Id)
                                         .FirstOrDefaultAsync();

            if (profilId == null)
                return NotFound();

            return Ok(profilId);
        }

        // NEW: POST api/profil/match
        [HttpPost("match")]
        public async Task<IActionResult> Match([FromBody] OfferTextOnly body, CancellationToken ct)
        {
            if (body is null || string.IsNullOrWhiteSpace(body.OfferText))
                return BadRequest("offerText est requis.");

            var results = await _matching.MatchAsync(body.OfferText, 50, ct); // 50 en dur
            return Ok(results);
        }

        // ====== QuestPDF ======
        /// <summary>Génère un CV PDF (moteur QuestPDF).</summary>
        /// <param name="template">simple (défaut) | diag (diagnostic du mapping)</param>
        /// <param name="lang">fr (défaut) | en</param>
        /// <param name="debug">si true, retourne le JSON interprété</param>
        [HttpGet("{id:int}/cv")]
        [SwaggerOperation(Summary = "Générer CV (QuestPDF)", OperationId = "ExportCv")]
        [Produces("application/pdf", "application/json")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ExportCv(
        int id,
        [FromQuery] string template = "enterprise",
        [FromQuery] string lang = "fr",
        [FromQuery] bool debug = false,
        [FromServices] ICvPdfRenderer renderer = null!)
        {
            var profil = await _context.Profils.FindAsync(id);
            if (profil == null) return NotFound();

            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            jsonOptions.Converters.Add(new LanguesFlexibleConverter());
            jsonOptions.Converters.Add(new FormationFlexibleConverter());

            CvData? data;
            string raw;
            try
            {
                // DonneesJson peut être null -> éviter NullReference
                raw = profil.DonneesJson?.RootElement.GetRawText() ?? "{}";
                data = System.Text.Json.JsonSerializer.Deserialize<CvData>(raw, jsonOptions) ?? new CvData();
            }
            catch (Exception ex)
            {
                return BadRequest($"Erreur de désérialisation CvData : {ex.Message}");
            }

            // Debug JSON interprété
            if (debug)
                return new JsonResult(new { rawJson = raw, parsed = data }) { ContentType = "application/json" };

            // Injection de la photo DB dans le modèle utilisé par le renderer
            // (nécessite la propriété byte[]? Photo dans CvData avec [JsonIgnore])
            if (profil.Photo != null && profil.Photo.Length > 0)
                data.Photo = profil.Photo;

            var pdf = renderer.Render(data, template, lang);

            var nomSafe = string.IsNullOrWhiteSpace(data.Nom) ? "Profil" : data.Nom;
            var prenomSafe = data.Prenom ?? "";
            var fileName = $"{nomSafe}{prenomSafe}_CV.pdf".Replace(' ','_');

            return File(pdf, "application/pdf", fileName);
        }

        // Upload
        [HttpPost("{id:int}/photo")]
        [RequestSizeLimit(5_000_000)]
        public async Task<IActionResult> UploadPhoto(int id, IFormFile file)
        {
            var profil = await _context.Profils.FindAsync(id);
            if (profil == null) return NotFound();
            if (file == null || file.Length == 0) return BadRequest("Fichier manquant.");

            var ok = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!ok.Contains(file.ContentType)) return BadRequest("Formats autorisés: jpg, png, webp.");

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            profil.Photo = ms.ToArray();
            profil.PhotoContentType = file.ContentType;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // Download
        [HttpGet("{id:int}/photo")]
        public async Task<IActionResult> GetPhoto(int id)
        {
            var profil = await _context.Profils.FindAsync(id);
            if (profil == null || profil.Photo == null) return NotFound();

            var ct = string.IsNullOrWhiteSpace(profil.PhotoContentType) ? "application/octet-stream" : profil.PhotoContentType;
            return File(profil.Photo, ct);
        }


    }

}

public class OfferTextOnly { public string OfferText { get; set; } = string.Empty; }


