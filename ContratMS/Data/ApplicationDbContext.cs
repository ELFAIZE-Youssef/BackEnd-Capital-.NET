using Microsoft.EntityFrameworkCore;
using ContratMS.Models;

namespace ContratMS.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Article> Articles { get; set; } = default!;
        public DbSet<Contrat> Contrats { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unicité par Type + Ordre (empêche deux articles du même type avec le même ordre)
            modelBuilder.Entity<Article>()
                .HasIndex(a => new { a.Type, a.Ordre })
                .IsUnique();

        }
    }
}