namespace DocumentsMS.Dtos;

public class DocumentResponse
{
    public Guid Id { get; set; }
    public string Type { get; set; } = default!;
    public DateOnly ValidUntil { get; set; }
    public DateTime CreatedAt { get; set; }
    public int VendorId { get; set; }
}
