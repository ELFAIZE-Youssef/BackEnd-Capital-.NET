using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ProfilMS.Models;
using System.Text.Json;

namespace ProfilMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Profil> Profils { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var jsonConverter = new ValueConverter<JsonDocument?, string>(
                v => v != null ? v.RootElement.GetRawText() : null,
                v => !string.IsNullOrEmpty(v) ? JsonDocument.Parse(v, new JsonDocumentOptions()) : null
            );

            modelBuilder.Entity<Profil>()
                .Property(p => p.DonneesJson)
                .HasConversion(jsonConverter);
        }
    }
}
