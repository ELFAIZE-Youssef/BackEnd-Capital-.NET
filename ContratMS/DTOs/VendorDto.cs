using System.Text.Json;

namespace ContratMS.Dtos
{
    public class VendorDto
    {
        public int Id { get; set; }
        public JsonDocument? DonneesJson { get; set; }
    }
}
