using CraMicroService.Data;
using CraMicroService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CraMicroService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CratController : ControllerBase
    {
        private readonly ICratService _cratService;
        private readonly ApplicationDbContext _context;

        public CratController(ICratService cratService, ApplicationDbContext context)
        {
            _cratService = cratService;
            _context = context;
        }

        [HttpPost("generate")]
        public IActionResult GenererCrats([FromBody] CratGenerationRequest request)
        {
            // 1. Supprimer les anciens CRATs pour cette affectation
            var anciensCrats = _context.Crats
                .Where(c => c.AffectationId == request.AffectationId)
                .ToList();

            if (anciensCrats.Any())
            {
                var anciensJours = _context.CratJours
                    .Where(j => anciensCrats.Select(c => c.Id).Contains(j.CratId));
                _context.CratJours.RemoveRange(anciensJours);
                _context.Crats.RemoveRange(anciensCrats);
                _context.SaveChanges();
            }

            // 2. Calcul de la plage de dates
            var dateDebut = request.DateDebut.Date;
            var dateFin = dateDebut.AddDays(request.DureeEnJours - 1);
            var joursTous = new List<CratJour>();
            var crats = new List<Crat>();

            var currentDate = dateDebut;

            while (currentDate <= dateFin)
            {
                // Début du CRAT dans ce mois
                var startOfCrat = currentDate;

                // Fin du mois en cours
                var endOfMonth = new DateTime(currentDate.Year, currentDate.Month, DateTime.DaysInMonth(currentDate.Year, currentDate.Month));

                // Fin du CRAT = min(dateFin, fin du mois)
                var endOfCrat = (endOfMonth < dateFin) ? endOfMonth : dateFin;

                var nombreJours = (endOfCrat - startOfCrat).Days + 1;

                var crat = new Crat
                {
                    AffectationId = request.AffectationId,
                    Mois = new DateTime(currentDate.Year, currentDate.Month, 1),
                    NombreJours = nombreJours
                };

                _context.Crats.Add(crat);
                _context.SaveChanges(); // Génère l'ID

                var jours = new List<CratJour>();

                for (DateTime d = startOfCrat; d <= endOfCrat; d = d.AddDays(1))
                {
                    jours.Add(new CratJour
                    {
                        CratId = crat.Id,
                        Date = d,
                        JourSemaine = d.ToString("dddd", new System.Globalization.CultureInfo("fr-FR")),
                        Am = false,
                        Pm = false
                    });
                }

                _context.CratJours.AddRange(jours);
                _context.SaveChanges();

                crats.Add(crat);
                joursTous.AddRange(jours);

                // Passe au mois suivant
                currentDate = endOfCrat.AddDays(1);
            }

            return Ok(new { Crats = crats, Jours = joursTous });
        }
        [HttpGet("cratbyId")]
        public async Task<IActionResult> GetCratsById([FromQuery] long id)
        {


            var crats = await _context.Crats
                    .Where(c => c.AffectationId == id
                             && c.EstSigner == false
                             && c.Mois <= DateTime.Now)
                    .ToListAsync();

            return Ok(crats);
        }


        [HttpGet("giveInfoCrat/{id}")]
        public async Task<IActionResult> GiveInfoCrat(long id)
        {
            var sql = @"
        SELECT 
            JSON_VALUE(cl.DonneesJson, '$.Denomination') AS ClientDenomination,
            JSON_VALUE(p.DonneesJson, '$.prenom') + ' ' + JSON_VALUE(p.DonneesJson, '$.nom') AS profil
        FROM dbo.crats AS c
        INNER JOIN ClientProfils AS cp ON c.AffectationId = cp.id
        INNER JOIN Profils AS p ON p.Id = cp.ProfilId
        INNER JOIN Clients AS cl ON cp.ClientId = cl.Id
        WHERE c.id = @id;
    ";

            await using var connection = _context.Database.GetDbConnection();
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Parameters.Add(new Microsoft.Data.SqlClient.SqlParameter("@id", id));

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var result = new
                {
                    ClientDenomination = reader["ClientDenomination"]?.ToString(),
                    Profil = reader["profil"]?.ToString()
                };

                return Ok(result);
            }

            return NotFound();
        }

        [HttpGet("craJourbyId")]
        public async Task<IActionResult> GetCratJoursByCratId([FromQuery] long cratId)
        {
            var jours = await _context.CratJours
                .Where(j => j.CratId == cratId)
                .ToListAsync();

            return Ok(jours);
        }


        [HttpPut("updateJours")]
        public async Task<IActionResult> UpdateJours([FromBody] List<CratJour> jours)
        {
            foreach (var jour in jours)
            {
                var existing = await _context.CratJours.FindAsync(jour.Id);
                if (existing != null)
                {
                    existing.Am = jour.Am;
                    existing.Pm = jour.Pm;
                }
            }

            await _context.SaveChangesAsync();
            return NoContent();
        }
        [HttpPut("signer/{id}")]
        public async Task<IActionResult> SignerCrat(long id)
        {
            var crat = await _context.Crats.FindAsync(id);
            if (crat == null)
                return NotFound();

            crat.EstSigner = true;   
            await _context.SaveChangesAsync();

            return NoContent();
        }



    }

    public class CratGenerationRequest
    {
        public DateTime DateDebut { get; set; }
        public int DureeEnJours { get; set; }
        public long AffectationId { get; set; }
    }
}
