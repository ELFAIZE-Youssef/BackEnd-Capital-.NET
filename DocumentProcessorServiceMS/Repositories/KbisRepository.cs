using System.Collections.Generic;
using System.Threading.Tasks;

namespace DocumentProcessorService.Repositories
{
    public class KbisRepository
    {
        // Stockage temporaire en mémoire (même approche que pour le CV)
        private static readonly List<string> _jsonKbis = new();

        public Task InsertKbisAsync(string jsonData)
        {
            _jsonKbis.Add(jsonData);
            return Task.CompletedTask;
        }

        // Optionnel: pour debug
        public Task<List<string>> GetAllAsync()
            => Task.FromResult(_jsonKbis);
    }
}
