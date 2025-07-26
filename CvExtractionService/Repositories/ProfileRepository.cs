using System.Collections.Generic;
using System.Threading.Tasks;

namespace CvExtractionService.Repositories
{
    public class ProfileRepository
    {
        // Stockage temporaire en mémoire (liste statique)
        private static readonly List<string> _jsonProfiles = new List<string>();

        // Méthode pour insérer le JSON extrait
        public Task InsertProfileAsync(string jsonData)
        {
            _jsonProfiles.Add(jsonData);
            return Task.CompletedTask;
        }

        // (Optionnel) méthode pour récupérer tous les profils
        public Task<List<string>> GetAllProfilesAsync()
        {
            return Task.FromResult(_jsonProfiles);
        }
    }
}
