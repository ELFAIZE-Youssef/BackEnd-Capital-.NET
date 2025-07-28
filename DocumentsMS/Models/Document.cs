namespace DocumentsMS.Models;

public class Document
{
    public Guid Id { get; set; }

    // directement "Fiscal" ou "Social"
    public string Type { get; set; } = default!;

    public DateOnly ValidUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public int VendorId { get; set; }
}
