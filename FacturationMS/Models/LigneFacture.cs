using System;
using System.ComponentModel.DataAnnotations.Schema; // pour [Precision], [NotMapped]
using Microsoft.EntityFrameworkCore;               // pour [Precision]

namespace FacturationMS.Models
{
    public class LigneFacture
    {
        public Guid Id { get; set; }
        public Guid FactureId { get; set; }

        // ← Propriété de navigation à ajouter
        public Facture Facture { get; set; } = null!;

        public string Description { get; set; } = null!;

        [Precision(5, 2)]   // chiffre maximum 999.99
        public decimal Quantite { get; set; }

        public string Unite { get; set; } = "Tjm";

        [Precision(18, 2)]  // montant HT avec 2 décimales
        public decimal PrixUnitaire { get; set; }

        public decimal? PrixFournisseur { get; set; }

        [Precision(4, 2)]   // pour un taux de TVA comme 0.20
        public decimal TauxTVA { get; set; }

        // Ces propriétés calculées ne sont pas mappées en base
        [NotMapped]
        public decimal MontantHT => Quantite * PrixUnitaire;

        [NotMapped]
        public decimal MontantTVA => MontantHT * TauxTVA;

        [NotMapped]
        public decimal MontantTTC => MontantHT + MontantTVA;

    }
}
