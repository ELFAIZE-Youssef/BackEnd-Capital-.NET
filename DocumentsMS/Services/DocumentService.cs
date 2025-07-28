using DocumentsMS.Data;
using DocumentsMS.Dtos;
using DocumentsMS.Models;
using Microsoft.EntityFrameworkCore;

namespace DocumentsMS.Services;

public class DocumentService : IDocumentService
{
    private readonly DocumentsDbContext _db;

    public DocumentService(DocumentsDbContext db) => _db = db;

    public async Task<List<DocumentResponse>> GetValidByVendorAsync(int vendorId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var docs = await _db.Documents
            .AsNoTracking()
            .Where(d => d.VendorId == vendorId && d.ValidUntil >= today)
            .OrderByDescending(d => d.ValidUntil)
            .ToListAsync();

        return docs.Select(Map).ToList();
    }

    public async Task<DocumentResponse> CreateAsync(CreateDocumentRequest request)
    {
        var normalized = request.Type.Trim();
        if (!string.Equals(normalized, "Fiscal", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(normalized, "Social", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Type must be 'Fiscal' or 'Social'.");

        var entity = new Document
        {
            Id = Guid.NewGuid(),
            Type = char.ToUpper(normalized[0]) + normalized[1..].ToLower(),
            ValidUntil = request.ValidUntil,
            CreatedAt = DateTime.UtcNow,
            VendorId = request.VendorId
        };

        _db.Documents.Add(entity);
        await _db.SaveChangesAsync();

        return Map(entity);
    }

    private static DocumentResponse Map(Document d) => new()
    {
        Id = d.Id,
        Type = d.Type,
        ValidUntil = d.ValidUntil,
        CreatedAt = d.CreatedAt,
        VendorId = d.VendorId
    };
}
