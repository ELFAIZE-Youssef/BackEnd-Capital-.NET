namespace ContratMS.Dtos
{
    public class ClientProfilDto
    {
        public int Id { get; set; }
        public int ClientId { get; set; }
        public int ProfilId { get; set; } 

        public DateTime DateDebut { get; set; }
        public DateTime? DateFin { get; set; }
    }
}
