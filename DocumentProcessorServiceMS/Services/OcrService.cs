using Tesseract;

namespace DocumentProcessorService.Services
{
    public class OcrService
    {
        public string ExtractText(string imagePath)
        {
            using var engine = new TesseractEngine(@"./tessdata", "fra", EngineMode.Default);
            using var img = Pix.LoadFromFile(imagePath);
            using var page = engine.Process(img);
            return page.GetText();
        }
    }
}
