using DocumentsMS.Models;
using Microsoft.EntityFrameworkCore;

namespace DocumentsMS.Data;

public class DocumentsDbContext : DbContext
{
    public DocumentsDbContext(DbContextOptions<DocumentsDbContext> options) : base(options) { }

    public DbSet<Document> Documents => Set<Document>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var doc = modelBuilder.Entity<Document>();

        doc.ToTable("Documents");
        doc.HasKey(d => d.Id);

        doc.Property(d => d.Type)
           .HasColumnType("varchar(20)")
           .IsUnicode(false)
           .IsRequired();

        doc.Property(d => d.ValidUntil).HasColumnType("date");

        doc.Property(d => d.CreatedAt)
           .HasColumnType("datetime2")
           .HasDefaultValueSql("SYSUTCDATETIME()");

        // VendorId est maintenant requis
        doc.Property(d => d.VendorId).IsRequired();

        // ✅ Nouvelle contrainte: Type limité + VendorId non nul
        doc.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Doc_Type", "(Type IN ('Fiscal','Social'))");
            // Si tu gardes la colonne ClientId jusqu’à la migration de drop:
            // t.HasCheckConstraint("CK_Doc_VendorOnly", "(VendorId IS NOT NULL AND (ClientId IS NULL OR 1=1))");
        });
    }
}
