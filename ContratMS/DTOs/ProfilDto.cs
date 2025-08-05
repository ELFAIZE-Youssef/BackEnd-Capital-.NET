using System.Text.Json;

namespace ContratMS.Dtos
{
    public class ProfilDto
    {
        public int Id { get; set; }
        public int? IdFournisseur { get; set; }
        public JsonElement DonneesJson { get; set; }
    }
}
