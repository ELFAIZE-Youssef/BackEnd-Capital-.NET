namespace DocumentProcessorService.Models
{
    public class KbisData
    {
        public string Denomination { get; set; }
        public string Siren { get; set; }
        public string Adresse { get; set; }
        public string FormeJuridique { get; set; }
        public string DateImmatriculation { get; set; }
        public string CapitalSocial { get; set; }
        public List<string> Activites { get; set; }
        public string DateCommencement { get; set; }
        public Dirigeant Dirigeant { get; set; }
    }

    public class Dirigeant
    {
        public string Nom { get; set; }
        public string Prenom { get; set; }
        public string DateNaissance { get; set; }
        public string LieuNaissance { get; set; }
        public string Adresse { get; set; }
    }

}
