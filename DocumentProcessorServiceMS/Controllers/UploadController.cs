using Microsoft.AspNetCore.Mvc;
using DocumentProcessorService.Services;
using DocumentProcessorService.Repositories;

namespace DocumentProcessorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController : ControllerBase
    {
        private readonly FileHelper _fileHelper;
        private readonly PdfTextExtractor _extractor;
        private readonly OcrService _ocrService;
        private readonly OllamaService _ollama;
        private readonly KbisRepository _repo;

        public UploadController(
            FileHelper fileHelper,
            PdfTextExtractor extractor,
            OcrService ocrService,
            OllamaService ollama,
            KbisRepository repo)
        {
            _fileHelper = fileHelper;
            _extractor = extractor;
            _ocrService = ocrService;
            _ollama = ollama;
            _repo = repo;
        }

        [HttpPost("analyse")]
        public async Task<IActionResult> Analyse(IFormFile file)
        {
            if (file == null) return BadRequest("Fichier manquant.");

            var ext = Path.GetExtension(file.FileName).ToLower();
            var supported = new[] { ".pdf", ".jpg", ".jpeg", ".png" };
            if (!supported.Contains(ext))
                return BadRequest($"Format non supporté ({ext}).");

            var path = await _fileHelper.SaveFileAsync(file);

            string text;
            try
            {
                if (ext == ".pdf")
                {
                    text = _extractor.ExtractText(path);
                    if (string.IsNullOrWhiteSpace(text))
                        text = _ocrService.ExtractText(path);
                }
                else
                {
                    text = _ocrService.ExtractText(path);
                }

                if (string.IsNullOrWhiteSpace(text))
                    return BadRequest("Aucun texte extrait.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur extraction : {ex.Message}");
            }
            finally
            {
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }

            try
            {
                // On force ici le type "kbis"
                var json = await _ollama.StructureTextAsync(text, "kbis");
                return Ok(json); // JSON propre prêt pour le front
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur Ollama : {ex.Message}");
            }
        }

        [HttpPost("valider")]
        public async Task<IActionResult> Valider([FromBody] object data)
        {
            if (data == null) return BadRequest("Données manquantes.");

            try
            {
                var jsonString = data.ToString();
                await _repo.InsertKbisAsync(jsonString);
                return Ok("Données KBIS validées et stockées.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur enregistrement : {ex.Message}");
            }
        }
    }
}
