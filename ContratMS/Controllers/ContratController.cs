using ContratMS.Data;
using ContratMS.Models;
using ContratMS.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ContratMS.Dtos;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace ContratMS.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ContratController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IContratGenerator _generator;

        private readonly HttpClient _clientMs;
        private readonly HttpClient _fournisseur;
        private readonly HttpClient _missionMs;
        private readonly HttpClient _profilMs;
        private readonly IPdfService _pdfService;

        public ContratController(
            ApplicationDbContext context,
            IContratGenerator generator,
            IHttpClientFactory httpClientFactory,
            IPdfService pdfService)
        {
            _context = context;
            _generator = generator;
            _pdfService = pdfService;
            _clientMs = httpClientFactory.CreateClient("ClientMS");
            _fournisseur = httpClientFactory.CreateClient("Fournisseur");
            _missionMs = httpClientFactory.CreateClient("MissionMS");
            _profilMs = httpClientFactory.CreateClient("ProfilMS");
        }

        [HttpPost("generer-pdf")]
        public async Task<IActionResult> GenererPdfContrat([FromBody] ContratData data)
        {
            var clientProfil = await _missionMs.GetFromJsonAsync<ClientProfilDto>($"api/ClientProfil/{data.ClientProfilId}");
            if (clientProfil == null) return NotFound("ClientProfil non trouvé.");

            var client = await _clientMs.GetFromJsonAsync<ClientDto>($"api/Client/{clientProfil.ClientId}");
            if (client == null) return NotFound("Client non trouvé.");

            data.ClientContenu = client?.DonneesJson?.RootElement.GetRawText();
            data.DateDebut = clientProfil.DateDebut;
            data.DateFin = clientProfil.DateFin ?? DateTime.UtcNow.AddMonths(1);

            var profil = await _profilMs.GetFromJsonAsync<ProfilDto>($"api/Profil/{clientProfil.ProfilId}");
            if (profil == null) return NotFound("Profil non trouvé.");

            var clientInfos = JsonSerializer.Deserialize<InfosSociete>(data.ClientContenu ?? "");
            var fichiers = new List<(byte[] Bytes, string FileName)>();

            // 📄 GÉNÉRER CONTRAT CLIENT
            var articlesClient = await _context.Articles
                .Where(a => a.Type.ToLower() == "client")
                .OrderBy(a => a.Ordre)
                .ToListAsync();

            if (!articlesClient.Any())
                return BadRequest("Aucun article pour type client.");

            data.Type = "client";
            var contenuClient = _generator.GenererContrat(articlesClient, data, clientInfos, null);
            var pdfClientBytes = _pdfService.GenererPdf(contenuClient);

            // 📁 ENREGISTRER CONTRAT CLIENT DANS wwwroot/contrats
            var fileNameClient = $"Contrat_Client_{DateTime.Now:yyyyMMddHHmmss}.pdf";
            var relativePathClient = Path.Combine("wwwroot", "contrats", fileNameClient);
            var fullPathClient = Path.Combine(Directory.GetCurrentDirectory(), relativePathClient);
            await System.IO.File.WriteAllBytesAsync(fullPathClient, pdfClientBytes);

            _context.Contrats.Add(new Contrat
            {
                ClientProfilId = data.ClientProfilId,
                FournisseurId = null,
                Type = "client",
                DateDebut = data.DateDebut,
                DateFin = data.DateFin,
                Contenu = contenuClient,
                CheminFichier = relativePathClient.Replace("\\", "/"),
                DateCreation = DateTime.UtcNow
            });

            fichiers.Add((pdfClientBytes, fileNameClient));

            // 📄 GÉNÉRER CONTRAT FOURNISSEUR
            if (profil.IdFournisseur != null)
            {
                var fournisseur = await _fournisseur.GetFromJsonAsync<VendorDto>($"api/vendor/{profil.IdFournisseur}");
                if (fournisseur == null)
                    return NotFound("Fournisseur non trouvé.");

                data.FournisseurContenu = fournisseur?.DonneesJson?.RootElement.GetRawText();
                data.FournisseurId = profil.IdFournisseur;
                var fournisseurInfos = JsonSerializer.Deserialize<InfosSociete>(data.FournisseurContenu ?? "");

                var articlesFournisseur = await _context.Articles
                    .Where(a => a.Type.ToLower() == "fournisseur")
                    .OrderBy(a => a.Ordre)
                    .ToListAsync();

                if (!articlesFournisseur.Any())
                    return BadRequest("Aucun article pour type fournisseur.");

                data.Type = "fournisseur";
                var contenuFournisseur = _generator.GenererContrat(articlesFournisseur, data, clientInfos, fournisseurInfos);
                var pdfFournisseurBytes = _pdfService.GenererPdf(contenuFournisseur);

                var fileNameFournisseur = $"Contrat_Fournisseur_{DateTime.Now:yyyyMMddHHmmss}.pdf";
                var relativePathFournisseur = Path.Combine("wwwroot", "contrats", fileNameFournisseur);
                var fullPathFournisseur = Path.Combine(Directory.GetCurrentDirectory(), relativePathFournisseur);
                await System.IO.File.WriteAllBytesAsync(fullPathFournisseur, pdfFournisseurBytes);

                _context.Contrats.Add(new Contrat
                {
                    ClientProfilId = data.ClientProfilId,
                    FournisseurId = profil.IdFournisseur,
                    Type = "fournisseur",
                    DateDebut = data.DateDebut,
                    DateFin = data.DateFin,
                    Contenu = contenuFournisseur,
                    CheminFichier = relativePathFournisseur.Replace("\\", "/"),
                    DateCreation = DateTime.UtcNow
                });

                fichiers.Add((pdfFournisseurBytes, fileNameFournisseur));
            }

            // ✅ Sauvegarder les contrats en BD
            await _context.SaveChangesAsync();

            // 🔁 Retourner 1 ou ZIP
            if (fichiers.Count == 1)
                return File(fichiers[0].Bytes, "application/pdf", fichiers[0].FileName);

            using var archiveStream = new MemoryStream();
            using (var archive = new System.IO.Compression.ZipArchive(archiveStream, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                foreach (var fichier in fichiers)
                {
                    var entry = archive.CreateEntry(fichier.FileName, System.IO.Compression.CompressionLevel.Fastest);
                    using var entryStream = entry.Open();
                    await entryStream.WriteAsync(fichier.Bytes);
                }
            }

            archiveStream.Seek(0, SeekOrigin.Begin);
            var zipName = $"Contrats_{DateTime.Now:yyyyMMddHHmmss}.zip";
            return File(archiveStream.ToArray(), "application/zip", zipName);
        }
    }
}
