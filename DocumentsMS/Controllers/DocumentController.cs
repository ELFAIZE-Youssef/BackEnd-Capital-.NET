using DocumentsMS.Dtos;
using DocumentsMS.Services;
using Microsoft.AspNetCore.Mvc;

namespace DocumentsMS.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DocumentController : ControllerBase
{
    private readonly IDocumentService _svc;
    public DocumentController(IDocumentService svc) => _svc = svc;

    // ❌ SUPPRIMÉ:
    // [HttpGet("client/{clientId:int}/valid")]

    // ✅ GARDÉ:
    [HttpGet("vendor/{vendorId:int}/valid")]
    public async Task<ActionResult<List<DocumentResponse>>> GetValidVendor(int vendorId)
        => Ok(await _svc.GetValidByVendorAsync(vendorId));

    [HttpPost]
    public async Task<ActionResult<DocumentResponse>> Create([FromBody] CreateDocumentRequest body)
    {
        var created = await _svc.CreateAsync(body);
        return Created(string.Empty, created);
    }
}
