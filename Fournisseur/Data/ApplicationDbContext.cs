using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;
using Fournisseur.Models;

namespace Fournisseur.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Vendor> Vendors { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var jsonConverter = new ValueConverter<JsonDocument?, string>(
                v => v != null ? v.RootElement.GetRawText() : null,
                v => !string.IsNullOrEmpty(v) ? JsonDocument.Parse(v, new JsonDocumentOptions()) : null
            );

            modelBuilder.Entity<Vendor>()
                .Property(v => v.DonneesJson)
                .HasConversion(jsonConverter);
        }
    }
}
