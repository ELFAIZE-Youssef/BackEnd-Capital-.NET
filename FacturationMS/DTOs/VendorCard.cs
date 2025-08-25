// DTOs/VendorCard.cs
using System.Text.Json;

namespace FacturationMS.DTOs
{
    internal sealed class VendorCard
    {
        public string? RaisonSociale { get; set; }
        public string? Adresse { get; set; }
        public string? Ville { get; set; }
        public string? CodePostal { get; set; }
        public string? Telephone { get; set; }
        public string? Email { get; set; }
        public string? Siret { get; set; }

        public static VendorCard FromJson(JsonDocument? doc)
        {
            var v = new VendorCard();
            if (doc is null) return v;

            var root = doc.RootElement;

            string Read(params string[] names)
            {
                foreach (var n in names)
                    if (root.TryGetProperty(n, out var e) && e.ValueKind == JsonValueKind.String)
                        return e.GetString() ?? "";
                return "";
            }

            v.RaisonSociale = Read("Denomination", "Nom", "RaisonSociale");
            v.Adresse = Read("Adresse", "Address", "Rue");
            v.CodePostal = Read("CodePostal", "CP", "PostalCode", "Zip");
            v.Ville = Read("Ville", "City", "Localite");
            v.Telephone = Read("Telephone", "Phone");
            v.Email = Read("Email", "Mail");
            v.Siret = Read("Siret", "SIRET", "Siren", "SIREN");

            return v;
        }
    }
}
