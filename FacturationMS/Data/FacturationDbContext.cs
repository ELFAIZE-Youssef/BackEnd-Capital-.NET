using FacturationMS.DTOs;          // CraSummaryDto
using FacturationMS.Models;        // Facture, LigneFacture
using Microsoft.EntityFrameworkCore;
using MissionMS.Models;            // ClientProfil
using FacturationMS.Data;          // ClientIdLookup (même assembly)

namespace FacturationMS.Data
{
    public class FacturationDbContext : DbContext
    {
        public FacturationDbContext(DbContextOptions<FacturationDbContext> opts)
            : base(opts) { }

        // === Tables de facturation ===
        public DbSet<Facture> Factures { get; set; } = null!;
        public DbSet<LigneFacture> LignesFacture { get; set; } = null!;

        // === Table des profils clients (depuis MissionMS) ===
        public DbSet<ClientProfil> ClientProfils { get; set; } = null!;

        // === Projections / vues sans clé ===
        public DbSet<CraSummaryDto> UnpaidCras { get; set; } = null!;

        // Lookup pour déduire ClientId depuis CraId (JOIN SQL)
        public DbSet<ClientIdLookup> ClientIdLookups => Set<ClientIdLookup>();

        public DbSet<PartyLookup> PartyLookup { get; set; }

        protected override void OnModelCreating(ModelBuilder model)
        {
            base.OnModelCreating(model);

            // --- Projection SQL pour CraSummaryDto (Keyless) ---
            model.Entity<CraSummaryDto>()
                 .HasNoKey()
                 .ToView(null);

            // --- Lookup ClientId (Keyless) ---
            model.Entity<ClientIdLookup>()
                 .HasNoKey()
                 .ToView(null);

            model.Entity<PartyLookup>().HasNoKey().ToView(null);

            // --- Nom de table pour LignesFacture ---
            model.Entity<LigneFacture>()
                 .ToTable("LignesFacture");

            // --- Relation 1-N : Facture -> LignesFacture ---
            model.Entity<Facture>()
                 .HasMany(f => f.Lignes)
                 .WithOne(l => l.Facture)
                 .HasForeignKey(l => l.FactureId)
                 .OnDelete(DeleteBehavior.Cascade);

            // --- Précisions décimales ---
            model.Entity<LigneFacture>(eb =>
            {
                eb.Property(l => l.Quantite).HasPrecision(5, 2);
                eb.Property(l => l.PrixUnitaire).HasPrecision(18, 2);
                eb.Property(l => l.TauxTVA).HasPrecision(4, 2);
            });

            // IMPORTANT :
            // Pas de RowVersion/IsRowVersion ici pour éviter les exceptions de concurrence
            // lors des ExecuteDeleteAsync sur les lignes.
        }
    }
}
