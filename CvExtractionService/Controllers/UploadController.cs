using Microsoft.AspNetCore.Mvc;
using CvExtractionService.Services;
using CvExtractionService.Repositories;
using Microsoft.AspNetCore.Http;

namespace CvExtractionService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadController : ControllerBase
    {
        private readonly FileHelper _fileHelper;
        private readonly PdfTextExtractor _extractor;
        private readonly OcrService _ocrService;
        private readonly OllamaService _ollama;
        private readonly ProfileRepository _profileRepo;

        public UploadController(
            FileHelper fileHelper,
            PdfTextExtractor extractor,
            OcrService ocrService,
            OllamaService ollama,
            ProfileRepository profileRepo)
        {
            _fileHelper = fileHelper;
            _extractor = extractor;
            _ocrService = ocrService;
            _ollama = ollama;
            _profileRepo = profileRepo;
        }

        [HttpPost("analyse")]
        public async Task<IActionResult> Analyse(IFormFile file)
        {
            if (file == null)
                return BadRequest("Fichier manquant.");

            var ext = Path.GetExtension(file.FileName).ToLower();
            var supportedExtensions = new[] { ".pdf", ".jpg", ".jpeg", ".png", ".docx" };
            if (!supportedExtensions.Contains(ext))
                return BadRequest($"Format non supporté ({ext}).");

            var path = await _fileHelper.SaveFileAsync(file);

            string text;
            try
            {
                if (ext == ".pdf")
                {
                    text = _extractor.ExtractText(path);
                    if (string.IsNullOrWhiteSpace(text))
                        text = _ocrService.ExtractText(path); // fallback OCR
                }
                else
                {
                    text = _ocrService.ExtractText(path); // OCR sur image
                }

                if (string.IsNullOrWhiteSpace(text))
                    return BadRequest("Aucun texte extrait.");

            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur extraction : {ex.Message}");
            }

            try
            {
                // On force le type "cv" ici
                var json = await _ollama.StructureTextAsync(text, "cv");
                return Ok(json);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur Ollama : {ex.Message}");
            }
            finally
            {
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
            }
        }

        [HttpPost("valider")]
        public async Task<IActionResult> Valider([FromBody] object data)
        {
            if (data == null)
                return BadRequest("Données manquantes.");

            try
            {
                var jsonString = data.ToString();
                await _profileRepo.InsertProfileAsync(jsonString);
                return Ok("Données CV validées et stockées.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erreur enregistrement : {ex.Message}");
            }
        }
    }
}
