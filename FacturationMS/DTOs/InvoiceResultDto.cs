namespace FacturationMS.DTOs
{
    public record InvoiceResultDto(
        byte[] PdfBytes,
        string FileName,
        string ContentType = "application/pdf"
    );
}
