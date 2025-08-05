namespace ContratMS.Models
{
    public class ContratData
    {
        public int ClientProfilId { get; set; }
        public int? FournisseurId { get; set; }

        public string Objet { get; set; } = string.Empty;
        public string LieuExecution { get; set; } = string.Empty;
        public string Type { get; set; } = "";


        public DateTime DateDebut { get; set; }
        public DateTime DateFin { get; set; }

        public string? ClientContenu { get; set; }     // ✅ nécessaire pour le JSON du client
        public string? FournisseurContenu { get; set; } // ✅ nécessaire pour le JSON du fournisseur
    }
}
