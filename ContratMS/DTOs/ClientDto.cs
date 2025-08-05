using System.Text.Json;

namespace ContratMS.Dtos
{
    public class ClientDto
    {
        public int Id { get; set; }
        public JsonDocument? DonneesJson { get; set; }
    }
}
