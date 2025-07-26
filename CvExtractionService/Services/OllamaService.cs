using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace CvExtractionService.Services
{
    public class OllamaService
    {
        public async Task<string> StructureTextAsync(string rawText, string type)
        {
            if (string.IsNullOrWhiteSpace(rawText))
                throw new ArgumentException("Le texte à structurer est vide.");

            var prompt = PromptBuilder.BuildPrompt(rawText, type);

            var body = new
            {
                model = "mistral",
                prompt = prompt,
                stream = false
            };

            using var client = new HttpClient
            {
                Timeout = TimeSpan.FromMinutes(5)
            };

            var response = await client.PostAsync("http://localhost:11434/api/generate",
                new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json"));

            if (!response.IsSuccessStatusCode)
                throw new Exception("Erreur lors de l’appel à Ollama : " + response.StatusCode);

            var result = await response.Content.ReadAsStringAsync();
            dynamic parsed = JsonConvert.DeserializeObject<dynamic>(result);

            return parsed.response.ToString();
        }
    }
}
