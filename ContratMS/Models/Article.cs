namespace ContratMS.Models
{
    public class Article
    {
        public int Id { get; set; }

        public string Titre { get; set; } = string.Empty;

        public string Contenu { get; set; } = string.Empty;

        /// <summary>
        /// "Client" ou "Fournisseur"
        /// </summary>
        public string Type { get; set; } = "Client";

        /// <summary>
        /// Ordre d'affichage dans le contrat
        /// </summary>
        public int Ordre { get; set; }
    }
}
