using System.Text.Json;

namespace ClientMS.Models
{
    public class Client
    {
        public int Id { get; set; }
        public JsonDocument? DonneesJson { get; set; }
    }
}
