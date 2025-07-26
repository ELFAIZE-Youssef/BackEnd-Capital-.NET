using System.Collections.Generic;

namespace CvExtractionService.Models
{
    public class CvData
    {
        public string Prenom { get; set; }
        public string Nom { get; set; }
        public string Email { get; set; }
        public string Telephone { get; set; }
        public string Ville { get; set; }
        public List<string> Competences { get; set; }
        public List<Experience> Experiences { get; set; }
        public List<Formation> Formations { get; set; }
        public List<Langue> Langues { get; set; }
        public List<string> CentresInteret { get; set; }
    }

    public class Experience
    {
        public string Poste { get; set; }
        public string Entreprise { get; set; }
        public string Debut { get; set; }
        public string Fin { get; set; }
    }

    public class Formation
    {
        public string Ecole { get; set; }
        public string Diplome { get; set; }
        public string Annee { get; set; }
    }

    public class Langue
    {
        public string Nom { get; set; }
        public string Niveau { get; set; }
    }
}
