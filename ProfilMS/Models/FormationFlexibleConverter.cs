using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProfilMS.Models
{
    public class FormationFlexibleConverter : JsonConverter<Formation>
    {
        public override Formation? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            string? ecole = null, diplome = null, annee = null;

            using var doc = JsonDocument.ParseValue(ref reader);
            var obj = doc.RootElement;

            // accepte institution/ecole
            if (obj.TryGetProperty("institution", out var inst) && inst.ValueKind == JsonValueKind.String)
                ecole = inst.GetString();
            if (obj.TryGetProperty("ecole", out var eco) && eco.ValueKind == JsonValueKind.String)
                ecole ??= eco.GetString();

            // accepte titre/diplome
            if (obj.TryGetProperty("titre", out var tit) && tit.ValueKind == JsonValueKind.String)
                diplome = tit.GetString();
            if (obj.TryGetProperty("diplome", out var dip) && dip.ValueKind == JsonValueKind.String)
                diplome ??= dip.GetString();

            if (obj.TryGetProperty("annee", out var an) && an.ValueKind == JsonValueKind.String)
                annee = an.GetString();

            return new Formation
            {
                Ecole = ecole ?? "",
                Diplome = diplome ?? "",
                Annee = annee ?? ""
            };
        }

        public override void Write(Utf8JsonWriter writer, Formation value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("ecole", value.Ecole);
            writer.WriteString("diplome", value.Diplome);
            writer.WriteString("annee", value.Annee);
            writer.WriteEndObject();
        }
    }
}
