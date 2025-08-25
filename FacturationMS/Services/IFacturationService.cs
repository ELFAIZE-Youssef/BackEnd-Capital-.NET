using FacturationMS.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FacturationMS.Services
{
    public interface IFacturationService
    {
        Task<IEnumerable<CraSummaryDto>> GetUnpaidOverdueCrasAsync();
        Task<InvoiceResultDto> CreateDraftInvoiceAsync(long craId);
        Task UpdateLinesAsync(Guid invoiceId, IEnumerable<LineInputDto> lines);
        Task<InvoiceResultDto> GeneratePdfAsync(Guid invoiceId);

    }
}
