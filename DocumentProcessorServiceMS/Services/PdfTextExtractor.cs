using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;


namespace DocumentProcessorService.Services
{
    public class PdfTextExtractor
    {
        public string ExtractText(string filePath)
        {
            var sb = new StringBuilder();
            using var document = PdfDocument.Open(filePath);
            foreach (var page in document.GetPages())
            {
                sb.AppendLine(page.Text);
            }
            return sb.ToString();
        }
    }
}
