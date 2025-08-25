using System.Text.Json;

namespace FacturationMS.DTOs
{
    public class ClientCard
    {
        public string? RaisonSociale { get; set; }
        public string? Adresse { get; set; }
        public string? CodePostal { get; set; }
        public string? Ville { get; set; }
        public string? Telephone { get; set; }
        public string? Email { get; set; }
        public string? Siret { get; set; }

        // JSON -> DTO (si tu as un JsonDocument en DB)
        public static ClientCard FromJson(JsonDocument? doc)
        {
            if (doc is null) return new ClientCard();

            string? Get(params string[] names)
            {
                foreach (var name in names)
                {
                    if (doc.RootElement.TryGetProperty(name, out var p) &&
                        p.ValueKind == JsonValueKind.String)
                        return p.GetString();
                }
                return null;
            }

            return new ClientCard
            {
                // on couvre plusieurs alias possibles
                RaisonSociale = Get("RaisonSociale", "Nom", "Denomination", "Dénomination"),
                Adresse = Get("Adresse", "Address", "Adresse1"),
                CodePostal = Get("CodePostal", "CP", "PostalCode"),
                Ville = Get("Ville", "City"),
                Telephone = Get("Telephone", "Tel", "Phone"),
                Email = Get("Email", "Courriel", "Mail"),
                Siret = Get("Siret", "SIRET", "Siren")
            };
        }

        // Surcharge si tu récupères une string JSON
        public static ClientCard FromJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new ClientCard();
            using var doc = JsonDocument.Parse(json);
            return FromJson(doc);
        }
    }
}
