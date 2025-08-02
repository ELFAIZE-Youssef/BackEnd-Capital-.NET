namespace MissionMS.Models
{
    public class ClientProfil
    {
        public int Id { get; set; }
        public int ProfilId { get; set; }
        public int ClientId { get; set; }
        public DateTime DateDebut { get; set; }
        public DateTime? DateFin { get; set; }
    }
}
