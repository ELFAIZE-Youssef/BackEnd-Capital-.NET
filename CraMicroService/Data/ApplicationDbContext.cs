using CraMicroService.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace CraMicroService.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }


        public DbSet<Crat> Crats { get; set; }
        public DbSet<CratJour> CratJours { get; set; }


        // Tu peux aussi ajouter d'autres DbSets plus tard, comme :
        // public DbSet<Affectation> Affectations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuration supplémentaire si besoin :
            modelBuilder.Entity<Crat>()
                .HasKey(c => c.Id);

            modelBuilder.Entity<Crat>()
                .Property(c => c.Mois)
                .IsRequired();

            modelBuilder.Entity<Crat>()
                .Property(c => c.NombreJours)
                .IsRequired();
        }
    }
}
