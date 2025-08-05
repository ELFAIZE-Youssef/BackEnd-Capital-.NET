using System.Text.Json.Serialization;

namespace ContratMS.Models
{
    public class InfosSociete
    {
        public string Denomination { get; set; } = "";
        public string Siren { get; set; } = "";
        public string Adresse { get; set; } = "";
        public string FormeJuridique { get; set; } = "";
        public string DateImmatriculation { get; set; } = "";

        [JsonConverter(typeof(ConverterStringOrDouble))]
        public double CapitalSocial { get; set; }
        public string DateCommencement { get; set; } = "";
        public List<string> Activites { get; set; } = new();
        public Dirigeant Dirigeant { get; set; } = new();
        public string Representant => $"{Dirigeant?.Prenom} {Dirigeant?.Nom}";

        // ✅ Champs pour Capital Conseil & Technologie
        public string Email { get; set; } = "";
        public string Telephone { get; set; } = "";
        public string RC { get; set; } = "";
        public string IF { get; set; } = "";
        public string Patente { get; set; } = "";
        public string CNSS { get; set; } = "";
    }

    public class Dirigeant
    {
        public string Nom { get; set; } = "";
        public string Prenom { get; set; } = "";
        public string DateNaissance { get; set; } = "";
        public string LieuNaissance { get; set; } = "";
        public string Adresse { get; set; } = "";
    }
}
