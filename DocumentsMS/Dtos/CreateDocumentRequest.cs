using System.ComponentModel.DataAnnotations;

namespace DocumentsMS.Dtos;

public class CreateDocumentRequest
{
    [Required]
    [RegularExpression("Fiscal|Social", ErrorMessage = "Type must be 'Fiscal' or 'Social'.")]
    public string Type { get; set; } = default!;

    [Required]
    public DateOnly ValidUntil { get; set; }

    public int VendorId { get; set; }   
}
