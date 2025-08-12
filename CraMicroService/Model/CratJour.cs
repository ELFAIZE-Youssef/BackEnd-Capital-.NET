using System;

namespace CraMicroService.Models
{
    public class CratJour
    {
        public long Id { get; set; }

        public long CratId { get; set; }              // clé étrangère vers Crat
        public DateTime Date { get; set; }            // date précise (ex: 2025-07-03)
        public string JourSemaine { get; set; }       // ex: "Lundi"

        public bool Am { get; set; }                  // travaillé avant-midi ?
        public bool Pm { get; set; }                  // travaillé après-midi ?
    }
}
