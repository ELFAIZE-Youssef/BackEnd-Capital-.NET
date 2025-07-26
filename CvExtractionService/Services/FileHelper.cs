using Microsoft.AspNetCore.Http;
using System.IO;
using System.Threading.Tasks;

namespace CvExtractionService.Services
{
    public class FileHelper
    {
        public async Task<string> SaveFileAsync(IFormFile file)
        {
            var folder = "Uploads";
            Directory.CreateDirectory(folder);

            var filePath = Path.Combine(folder, System.Guid.NewGuid() + Path.GetExtension(file.FileName));

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return filePath;
        }
    }
}
