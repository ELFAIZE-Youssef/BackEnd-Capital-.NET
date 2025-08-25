using System.Text.Json;
using System.Text.Json.Serialization;

public sealed class ClientApiDto
{
    public int Id { get; set; }
    // Par sécurité, mappe explicitement le nom JSON "donneesJson"
    [JsonPropertyName("donneesJson")]
    public JsonDocument? DonneesJson { get; set; }
}
