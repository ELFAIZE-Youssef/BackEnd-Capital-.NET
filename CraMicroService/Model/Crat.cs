using System;

namespace CraMicroService.Models
{
    public class Crat
    {
        public long Id { get; set; }
        public long AffectationId { get; set; }
        public DateTime Mois { get; set; } // ex: 2025-07-01
        public int NombreJours { get; set; } // max 30 (ou selon besoin)
        public bool EstPaye { get; set; } = false;
        public bool EstSigner { get; set; } = false;

        public List<CratJour> Jours { get; set; } = new List<CratJour>();

    }
}
