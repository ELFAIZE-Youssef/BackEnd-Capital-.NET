using Microsoft.AspNetCore.Http;

namespace DocumentProcessorService.Services
{
    public class FileHelper
    {
        public async Task<string> SaveFileAsync(IFormFile file)
        {
            var folder = "Uploads";
            Directory.CreateDirectory(folder);

            var filePath = Path.Combine(folder, Guid.NewGuid() + Path.GetExtension(file.FileName));

            using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            return filePath;
        }
    }
}
