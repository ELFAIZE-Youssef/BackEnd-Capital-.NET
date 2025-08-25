// DTOs/VendorApiDto.cs
using System.Text.Json;

namespace FacturationMS.DTOs
{
    public sealed class VendorApiDto
    {
        public int Id { get; set; }
        public JsonDocument? DonneesJson { get; set; }
    }
}
