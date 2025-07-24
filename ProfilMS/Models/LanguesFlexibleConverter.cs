using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProfilMS.Models;

public class LanguesFlexibleConverter : JsonConverter<List<Langue>>
{
    public override List<Langue>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var result = new List<Langue>();

        if (reader.TokenType != JsonTokenType.StartArray)
            return result;

        using var doc = JsonDocument.ParseValue(ref reader);
        foreach (var el in doc.RootElement.EnumerateArray())
        {
            if (el.ValueKind == JsonValueKind.String)
            {
                result.Add(new Langue { Nom = el.GetString() ?? string.Empty });
            }
            else if (el.ValueKind == JsonValueKind.Object)
            {
                var nom = el.TryGetProperty("nom", out var pNom) ? pNom.GetString() : null;
                var niveau = el.TryGetProperty("niveau", out var pNiv) ? pNiv.GetString() : null;
                if (!string.IsNullOrWhiteSpace(nom))
                    result.Add(new Langue { Nom = nom!, Niveau = niveau });
            }
        }
        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<Langue> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var l in value)
        {
            writer.WriteStartObject();
            writer.WriteString("nom", l.Nom);
            if (!string.IsNullOrWhiteSpace(l.Niveau))
                writer.WriteString("niveau", l.Niveau);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
