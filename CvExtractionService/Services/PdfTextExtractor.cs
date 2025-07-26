using UglyToad.PdfPig;
using System.Text;

namespace CvExtractionService.Services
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
