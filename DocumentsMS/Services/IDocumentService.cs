using DocumentsMS.Dtos;

namespace DocumentsMS.Services;

public interface IDocumentService
{
    Task<List<DocumentResponse>> GetValidByVendorAsync(int vendorId);
    Task<DocumentResponse> CreateAsync(CreateDocumentRequest request);
}
