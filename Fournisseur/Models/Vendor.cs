using System.Text.Json;

namespace Fournisseur.Models
{
    public class Vendor
    {
        public int Id { get; set; }
        public JsonDocument? DonneesJson { get; set; }
        
    }
}