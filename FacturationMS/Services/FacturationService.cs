using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

using FacturationMS.Data;
using FacturationMS.DTOs;
using FacturationMS.Models;

using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

// QuestPDF
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Hosting;

namespace FacturationMS.Services
{
    public class FacturationService : IFacturationService
    {
        private readonly FacturationDbContext _ctx;
        private readonly HttpClient _craApi;      // CRA (jours)
        private readonly HttpClient _clientApi;   // ClientMS (fiche client)
        private readonly HttpClient _vendorApi;   // FournisseurMS (fiche fournisseur)
        private readonly CompanyOptions _company = new();

        public FacturationService(
        FacturationDbContext ctx,
        IHttpClientFactory httpFactory,
        IWebHostEnvironment env)   // ⬅️ injecte l’environnement web
        {
            _ctx = ctx;
            _craApi = httpFactory.CreateClient("CraApi");
            _clientApi = httpFactory.CreateClient("ClientApi");
            _vendorApi = httpFactory.CreateClient("VendorApi");

            _company = new CompanyOptions
            {
                // chemin absolu vers wwwroot/images/logo-entreprise.png
                LogoPath = Path.Combine(env.WebRootPath, "images", "logo-entreprise.png")
            };

            QuestPDF.Settings.License = LicenseType.Community;
        }
        // ===============================================================
        // 1) CRA impayés + en retard (ta requête d'origine)
        // ===============================================================
        public async Task<IEnumerable<CraSummaryDto>> GetUnpaidOverdueCrasAsync()
        {
            var sql = @"
                SELECT 
                  c.Id          AS CraId,
                  cp.ClientId   AS ClientId,
                  c.Mois        AS Mois,
                  SUM(CAST(j.Am AS int) + CAST(j.Pm AS int)) AS TotalDemiJours,
                  EOMONTH(c.Mois) AS DateEcheance
                FROM Crats c
                JOIN CratJours j      ON j.CratId        = c.Id
                JOIN ClientProfils cp ON cp.Id           = c.AffectationId
                WHERE c.EstPaye = 0
                GROUP BY c.Id, cp.ClientId, c.Mois
                HAVING EOMONTH(c.Mois) < GETDATE();
            ";
            return await _ctx.UnpaidCras
                             .FromSqlRaw(sql)
                             .AsNoTracking()
                             .ToListAsync();
        }

        // ===============================================================
        // 2) Création brouillon : déduit automatiquement le ClientId via CraId
        // ===============================================================
        public async Task<InvoiceResultDto> CreateDraftInvoiceAsync(long craId)
        {
            var parties = await GetPartiesByCraIdAsync(craId);

            // 💡 pattern matching pour vérifier non-null + ClientId > 0
            if (parties is not { ClientId: > 0 } p)
                throw new InvalidOperationException($"Impossible de récupérer le ClientId pour le CRA {craId}.");

            // 💡 on récupère proprement les valeurs
            var clientId = p.ClientId;
            var vendorId = p.VendorId; // si jamais tu en as besoin ensuite

            var draft = new Facture
            {
                Id = Guid.NewGuid(),
                CraId = craId,
                ClientId = clientId,                          // ✅ plus d’accès direct à parties.ClientId
                Numero = $"{DateTime.UtcNow:yyyyMM}-{craId}",
                DateEmission = DateTime.UtcNow,
                DateEcheance = DateTime.UtcNow.AddDays(30),
                EstPaye = false
            };

            _ctx.Factures.Add(draft);
            await _ctx.SaveChangesAsync();

            return new InvoiceResultDto(Array.Empty<byte>(), draft.Id.ToString());
        }


        // ===============================================================
        // 3) Remplacer toutes les lignes (quantité calculée depuis CraMS)
        // ===============================================================
        public async Task UpdateLinesAsync(Guid invoiceId, IEnumerable<LineInputDto> lines)
        {
            var invoice = await _ctx.Factures
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.Id == invoiceId)
                ?? throw new KeyNotFoundException("Facture introuvable");

            // Détecter profil externe (VendorId > 0)
            var parties = await GetPartiesByCraIdAsync(invoice.CraId);
            var isExterne = parties?.VendorId is > 0;

            // Quantité calculée depuis CRA
            var jours = await _craApi.GetFromJsonAsync<List<CraJourDto>>(
                $"/api/crat/craJourbyId?cratId={invoice.CraId}"
            ) ?? new List<CraJourDto>();
            var qty = jours.Sum(j => (j.Am ? 1 : 0) + (j.Pm ? 1 : 0));

            // Purge et reset tracking
            await _ctx.LignesFacture.Where(l => l.FactureId == invoiceId).ExecuteDeleteAsync();
            _ctx.ChangeTracker.Entries<LigneFacture>()
                .Where(e => e.Entity.FactureId == invoiceId)
                .ToList()
                .ForEach(e => e.State = EntityState.Detached);

            const decimal TVA = 0.20m;

            var nouvellesLignes = lines.Select(dto => new LigneFacture
            {
                Id = Guid.NewGuid(),
                FactureId = invoiceId,
                Description = dto.Description,
                Quantite = qty,
                PrixUnitaire = dto.PrixUnitaire,
                PrixFournisseur = isExterne ? dto.PrixFournisseur ?? 0 : null, // ⟵ clé
                TauxTVA = TVA,
                Unite = "Tjm"
            });

            await _ctx.LignesFacture.AddRangeAsync(nouvellesLignes);
            await _ctx.SaveChangesAsync();
        }


        // ===============================================================
        // 4) Génération : PDF client (profil interne) ou ZIP (client+fournisseur)
        // ===============================================================
        public async Task<InvoiceResultDto> GeneratePdfAsync(Guid invoiceId)
        {
            // 1) Charger facture + lignes
            var invoice = await _ctx.Factures
                .Include(f => f.Lignes)
                .FirstOrDefaultAsync(f => f.Id == invoiceId)
                ?? throw new KeyNotFoundException("Facture introuvable");

            if (invoice.ClientId <= 0)
                throw new InvalidOperationException($"Facture {invoiceId}: ClientId manquant (0).");

            // 2) ClientMS robuste
            var clientDto = await _clientApi.GetFromJsonAsync<ClientApiDto>($"api/Client/{invoice.ClientId}");
            if (clientDto is null)
                throw new InvalidOperationException($"Client {invoice.ClientId} introuvable sur ClientMS.");

            var clientCard = ClientCard.FromJson(clientDto.DonneesJson);

            // 3) N° facture
            var numero = string.IsNullOrWhiteSpace(invoice.Numero)
                         ? $"FAC-{invoice.DateEmission:yyyyMMdd}-{invoice.Id.ToString()[..8]}"
                         : invoice.Numero;

            // 4) PDF CLIENT (toujours)
            var clientPdf = BuildClientPdf(invoice, clientCard, _company);

            // 5) Détecter fournisseur (profil externe)
            var parties = await GetPartiesByCraIdAsync(invoice.CraId);
            var vendorId = parties?.VendorId;

            if (vendorId is null || vendorId <= 0)
            {
                // Profil interne → PDF client
                return new InvoiceResultDto(clientPdf, $"Facture-de-client-{numero}.pdf");
            }

            // 6) Charger fournisseur via FournisseurMS
            var vendorCard = await GetVendorCardAsync(vendorId.Value);
            if (vendorCard is null)
            {
                // Si pas trouvable → on retourne au moins la facture client
                return new InvoiceResultDto(clientPdf, $"Facture-de-client-{numero}.pdf");
            }

            // 7) Préparer les lignes pour le fournisseur avec le bon prix
            var vendorLines = invoice.Lignes
                .OrderBy(l => l.Id)
                .Select(l => new LigneFacture
                {
                    Id = l.Id,
                    FactureId = l.FactureId,
                    Description = l.Description,
                    Quantite = l.Quantite,
                    PrixUnitaire = l.PrixFournisseur ?? l.PrixUnitaire, // <-- Utiliser prix fournisseur si dispo
                    TauxTVA = l.TauxTVA,
                    Unite = l.Unite
                })
                .ToList();

            // 8) PDF fournisseur avec lignes modifiées
            var vendorPdf = BuildVendorPdf(invoice, vendorCard, _company, vendorLines);


            // 8) ZIP des 2
            using var zipMs = new MemoryStream();
            using (var zip = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
            {
                var e1 = zip.CreateEntry($"Facture-de-client-{numero}.pdf");
                using (var s = e1.Open()) s.Write(clientPdf, 0, clientPdf.Length);

                var e2 = zip.CreateEntry($"Facture-de-fournisseur-{numero}.pdf");
                using (var s = e2.Open()) s.Write(vendorPdf, 0, vendorPdf.Length);
            }

            // ⬇️ ICI : ajouter le 3e argument "application/zip"
            return new InvoiceResultDto(zipMs.ToArray(), $"Factures-{numero}.zip", "application/zip");

        }

        // =========================== Helpers BDD (ADO.NET) ===========================

        /// <summary>
        /// Récupère ClientId et VendorId à partir du CRA (Cras → ClientProfils).
        /// Pas besoin de DbSet / entité cléless : on passe par ADO.NET.
        /// </summary>
        // Pas besoin d'ouvrir une connexion ni de créer un DbCommand.
        // EF gère tout, y compris la connection string.

        private async Task<(int ClientId, int? VendorId)?> GetPartiesByCraIdAsync(long craId)
        {
            var row = await _ctx.PartyLookup
                .FromSqlInterpolated($@"
            SELECT TOP(1)
                cp.ClientId,
                p.IdFournisseur AS VendorId
            FROM Crats c
            JOIN ClientProfils cp ON cp.Id = c.AffectationId
            JOIN Profils       p  ON p.Id  = cp.ProfilId
            WHERE c.Id = {craId}    -- <-- pas de ; ici
        ")                         // <-- pas de ; dans la chaîne
                .AsNoTracking()
                .FirstOrDefaultAsync();

            return row is null ? null : (row.ClientId, row.VendorId);
        }




        // =========================== Helpers MS Fournisseur ===========================

        private async Task<VendorCard?> GetVendorCardAsync(int vendorId)
        {
            var path = $"api/Vendor/{vendorId}"; // adapte à ta vraie route
            using var resp = await _vendorApi.GetAsync(path);
            if (!resp.IsSuccessStatusCode)
                return null;

            var json = await resp.Content.ReadAsStringAsync();
            var dto = JsonSerializer.Deserialize<VendorApiDto>(
                json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return dto is null ? null : VendorCard.FromJson(dto.DonneesJson);
        }

        // =========================== Construction des PDFs ===========================

        private byte[] BuildClientPdf(Facture invoice, ClientCard client, CompanyOptions company)
        {
            using var ms = new MemoryStream();

            Document.Create(root =>
            {
                root.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(t => t.FontSize(10));

                    // ENTÊTE + SIRET (client à gauche, bloc facture + société à droite)
                    page.Header().Element(c => ComposeHeaderWithSiret(
                        c, company, client, GetNumero(invoice), invoice.DateEmission, invoice.DateEcheance, TryLoadLogo(company)
                    ));

                    // CONTENU
                    page.Content().PaddingTop(10).PaddingBottom(14)
                        .Element(c => ComposeContentLikeSample(
                            c, invoice.Lignes.OrderBy(l => l.Id).ToList(), company, invoice.DateEmission
                        ));

                    // PIED
                    page.Footer().AlignCenter()
                        .Text($"{company.Name} · SIRET {company.Siret}")
                        .FontSize(9).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf(ms);

            return ms.ToArray();
        }

        private byte[] BuildVendorPdf(Facture invoice, VendorCard vendor, CompanyOptions company, List<LigneFacture> linesForVendor)

        {
            using var ms = new MemoryStream();

            Document.Create(root =>
            {
                root.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(24);
                    page.DefaultTextStyle(t => t.FontSize(10));

                    // ENTÊTE FOURNISSEUR : on inverse les rôles (vendeur=fournisseur, acheteur=Company)
                    page.Header().Element(c => ComposeVendorHeader(
                         c,
                         company,
                         vendor,
                         GetNumeroVendor(invoice),
                         invoice.DateEmission,
                         invoice.DateEcheance,
                         TryLoadLogo(company)          // ⬅️ on passe les bytes du logo
                    ));


                    // CONTENU (mêmes lignes / mêmes totaux)
                    page.Content().PaddingTop(10).PaddingBottom(14)
     .Element(c => ComposeContentLikeSample(c, linesForVendor, company, invoice.DateEmission));


                    page.Footer().AlignCenter()
                        .Text($"{vendor.RaisonSociale} · SIRET {vendor.Siret}")
                        .FontSize(9).FontColor(Colors.Grey.Medium);
                });
            }).GeneratePdf(ms);

            return ms.ToArray();
        }

        private static string GetNumero(Facture invoice) =>
            string.IsNullOrWhiteSpace(invoice.Numero)
                ? $"FAC-{invoice.DateEmission:yyyyMMdd}-{invoice.Id.ToString()[..8]}"
                : invoice.Numero;

        private static string GetNumeroVendor(Facture invoice) =>
            $"V-{invoice.DateEmission:yyyyMM}-{invoice.Id.ToString()[..6]}"; // simple préfixe distinct

        private static byte[]? TryLoadLogo(CompanyOptions company)
        {
            if (!string.IsNullOrWhiteSpace(company.LogoPath) && File.Exists(company.LogoPath))
                return File.ReadAllBytes(company.LogoPath);
            return null;
        }

        // ======= Mise en page (tes Compose* repris/adaptés) =======

        private static void ComposeHeaderWithSiret(
            IContainer container,
            CompanyOptions company,
            ClientCard client,
            string numero,
            DateTime dateEmission,
            DateTime? dateEcheance,
            byte[]? logoBytes)
        {
            container.Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.Spacing(12);

                    // Gauche : logo + CLIENT
                    row.RelativeItem(8).Column(left =>
                    {
                        left.Spacing(8);

                        left.Item().Element(e =>
                        {
                            if (logoBytes is not null) e.Height(48).Image(logoBytes);
                            else if (!string.IsNullOrWhiteSpace(company.LogoPath) && File.Exists(company.LogoPath))
                                e.Height(48).Image(company.LogoPath, ImageScaling.FitArea);
                        });

                        left.Item().Column(cc =>
                        {
                            cc.Spacing(2);
                            if (!string.IsNullOrWhiteSpace(client.RaisonSociale))
                                cc.Item().Text(client.RaisonSociale).Bold();
                            if (!string.IsNullOrWhiteSpace(client.Adresse))
                                cc.Item().Text(client.Adresse);
                            var cpVille = string.Join(" ", new[] { client.CodePostal, client.Ville }.Where(s => !string.IsNullOrWhiteSpace(s)));
                            if (!string.IsNullOrWhiteSpace(cpVille))
                                cc.Item().Text(cpVille);
                            if (!string.IsNullOrWhiteSpace(client.Telephone))
                                cc.Item().Text(client.Telephone);
                            if (!string.IsNullOrWhiteSpace(client.Email))
                                cc.Item().Text(client.Email);
                        });

                        left.Item().Height(6);
                    });

                    // Droite : bloc facture + société
                    row.RelativeItem(8).Column(right =>
                    {
                        right.Item()
                             .Border(0.6f).BorderColor(Colors.Grey.Lighten2)
                             .Background(Colors.Grey.Lighten5)
                             .Padding(8)
                             .Column(b =>
                             {
                                 b.Spacing(2);
                                 b.Item().AlignCenter().Text($"FACTURE - {numero}").Bold().FontSize(16);
                                 b.Item().AlignCenter().Text(t => { t.Span("Date de facturation: ").SemiBold(); t.Span($"{dateEmission:dd/MM/yyyy}"); });
                                 b.Item().AlignCenter().Text(t =>
                                 {
                                     t.Span("Échéance: ").SemiBold();
                                     t.Span(dateEcheance.HasValue ? dateEcheance.Value.ToString("dd/MM/yyyy") : "À la réception de la facture");
                                 });
                                 if (!string.IsNullOrWhiteSpace(company.OperationType))
                                     b.Item().AlignCenter().Text(t => { t.Span("Type d’opération: ").SemiBold(); t.Span(company.OperationType!); });
                             });

                        right.Item().Height(10);

                        right.Item().Column(sc =>
                        {
                            sc.Spacing(2);
                            sc.Item().AlignRight().Text(company.Name).Bold();
                            sc.Item().AlignRight().Text(company.AddressLine1.ToUpperInvariant());
                            if (!string.IsNullOrWhiteSpace(company.AddressLine2))
                                sc.Item().AlignRight().Text(company.AddressLine2.ToUpperInvariant());
                        });
                    });
                });

                if (!string.IsNullOrWhiteSpace(client.Siret))
                {
                    col.Item().PaddingTop(10)
                       .AlignCenter()
                       .Text($"Numéro de SIRET {client.Siret}")
                       .FontColor(Colors.Grey.Darken1);

                    col.Item().Height(12);
                }
            });
        }

        private static void ComposeVendorHeader(
    IContainer container,
    CompanyOptions company,
    VendorCard vendor,
    string numero,
    DateTime dateEmission,
    DateTime? dateEcheance,
    byte[]? logoBytes = null)
        {
            container.Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.Spacing(12);

                    // ====== COLONNE GAUCHE : LOGO + INFOS FOURNISSEUR ======
                    row.RelativeItem(8).Column(left =>
                    {
                        left.Spacing(8);

                        // --- LOGO (même logique que pour la facture client) ---
                        left.Item().Element(e =>
                        {
                            if (logoBytes is not null)
                                e.Height(48).Image(logoBytes);
                            else if (!string.IsNullOrWhiteSpace(company.LogoPath) && File.Exists(company.LogoPath))
                                e.Height(48).Image(company.LogoPath, ImageScaling.FitArea);
                        });

                        // --- Infos fournisseur ---
                        left.Item().Column(lc =>
                        {
                            lc.Spacing(2);
                            if (!string.IsNullOrWhiteSpace(vendor.RaisonSociale))
                                lc.Item().Text(vendor.RaisonSociale).Bold();
                            if (!string.IsNullOrWhiteSpace(vendor.Adresse))
                                lc.Item().Text(vendor.Adresse);

                            var cpVille = string.Join(" ", new[] { vendor.CodePostal, vendor.Ville }
                                                        .Where(s => !string.IsNullOrWhiteSpace(s)));
                            if (!string.IsNullOrWhiteSpace(cpVille))
                                lc.Item().Text(cpVille);

                            if (!string.IsNullOrWhiteSpace(vendor.Telephone))
                                lc.Item().Text(vendor.Telephone);
                            if (!string.IsNullOrWhiteSpace(vendor.Email))
                                lc.Item().Text(vendor.Email);
                            if (!string.IsNullOrWhiteSpace(vendor.Siret))
                                lc.Item().Text($"SIRET: {vendor.Siret}");
                        });
                    });

                    // ====== COLONNE DROITE : BLOC FACTURE + ADRESSE SOCIÉTÉ ======
                    row.RelativeItem(8).Column(right =>
                    {
                        right.Item()
                             .Border(0.6f).BorderColor(Colors.Grey.Lighten2)
                             .Background(Colors.Grey.Lighten5)
                             .Padding(8)
                             .Column(b =>
                             {
                                 b.Spacing(2);
                                 b.Item().AlignCenter().Text($"FACTURE FOURNISSEUR - {numero}")
                                    .Bold().FontSize(16);

                                 b.Item().AlignCenter().Text(t =>
                                 {
                                     t.Span("Date de facturation: ").SemiBold();
                                     t.Span($"{dateEmission:dd/MM/yyyy}");
                                 });

                                 b.Item().AlignCenter().Text(t =>
                                 {
                                     t.Span("Échéance: ").SemiBold();
                                     t.Span(dateEcheance.HasValue
                                            ? dateEcheance.Value.ToString("dd/MM/yyyy")
                                            : "À la réception de la facture");
                                 });

                                 if (!string.IsNullOrWhiteSpace(company.OperationType))
                                     b.Item().AlignCenter().Text(t =>
                                     {
                                         t.Span("Type d’opération: ").SemiBold();
                                         t.Span(company.OperationType!);
                                     });
                             });

                        right.Item().Height(10);

                        right.Item().Column(sc =>
                        {
                            sc.Spacing(2);
                            sc.Item().AlignRight().Text(company.Name).Bold();
                            sc.Item().AlignRight().Text(company.AddressLine1.ToUpperInvariant());
                            if (!string.IsNullOrWhiteSpace(company.AddressLine2))
                                sc.Item().AlignRight().Text(company.AddressLine2.ToUpperInvariant());
                            if (!string.IsNullOrWhiteSpace(company.Siret))
                                sc.Item().AlignRight().Text($"SIRET: {company.Siret}");
                        });
                    });
                });
            });
        }


        private static void ComposeContentLikeSample(
            IContainer container,
            List<LigneFacture> lines,
            CompanyOptions company,
            DateTime factureDate)
        {
            var groups = lines.GroupBy(l => l.TauxTVA).Select(g => new
            {
                Taux = g.Key,
                Base = g.Sum(x => x.Quantite * x.PrixUnitaire),
                TVA = g.Sum(x => (x.Quantite * x.PrixUnitaire) * x.TauxTVA)
            }).OrderBy(g => g.Taux).ToList();

            var totalHT = groups.Sum(g => g.Base);
            var totalTVA = groups.Sum(g => g.TVA);
            var totalTTC = totalHT + totalTVA;

            container.Column(col =>
            {
                col.Spacing(10);

                col.Item().Height(6);  // petit espace

                col.Item().Element(c => ComposeTableLikeSample(c, lines, factureDate));

                col.Item().PaddingTop(8).LineHorizontal(1.2f).LineColor(Colors.Grey.Darken1);

                col.Item().Height(8);

                col.Item().Row(row =>
                {
                    row.Spacing(12);
                    row.RelativeItem(9).Element(c => ComposePaymentBox(c, company));
                    row.RelativeItem(7).Element(c => ComposeTotalsBox(c, groups, totalHT, totalTVA, totalTTC));
                });
            });
        }

        private static void ComposeTableLikeSample(IContainer container, List<LigneFacture> lines, DateTime factureDate)
        {
            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(8);    // Description
                    columns.RelativeColumn(3);    // Date
                    columns.RelativeColumn(2);    // Qté
                    columns.RelativeColumn(2);    // Unité
                    columns.RelativeColumn(3);    // PU (€)
                    columns.RelativeColumn(2.5f); // TVA
                    columns.RelativeColumn(3.5f); // Montant
                });

                // Header
                table.Header(h =>
                {
                    void H(string t, bool right = false, bool center = false) =>
                        h.Cell().Background(Colors.Grey.Lighten3)
                         .PaddingVertical(5).PaddingHorizontal(6)
                         .DefaultTextStyle(x => x.SemiBold())
                         .Element(c => right ? c.AlignRight() : center ? c.AlignCenter() : c)
                         .Text(t);

                    H("Description"); H("Date");
                    H("Qté", true); H("Unité", center: true);
                    H("Prix unitaire", true); H("TVA", true); H("Montant", true);
                });

                // Rows
                foreach (var l in lines)
                {
                    var ht = l.Quantite * l.PrixUnitaire;
                    var montant = ht + (ht * l.TauxTVA);

                    IContainer Cell() => table.Cell().PaddingVertical(6).PaddingHorizontal(6)
                                          .BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2);

                    Cell().DefaultTextStyle(s => s.WrapAnywhere()).Text(l.Description ?? "");
                    Cell().Text(factureDate.ToString("dd/MM/yyyy"));
                    Cell().AlignRight().Text($"{l.Quantite:n2}");
                    Cell().AlignCenter().Text(l.Unite ?? "Tjm");
                    Cell().AlignRight().Text($"{l.PrixUnitaire:n2} €");
                    Cell().AlignRight().Text($"{l.TauxTVA * 100m:0.##} %");
                    Cell().AlignRight().Text($"{montant:n2} €");
                }
            });
        }

        private static void ComposeTotalsBox(IContainer container, IEnumerable<dynamic> groups, decimal totalHT, decimal totalTVA, decimal totalTTC)
        {
            container.AlignRight()
                .Padding(10)
                .Background(Colors.Grey.Lighten5)
                .Border(0.6f).BorderColor(Colors.Grey.Lighten2)
                .MaxWidth(300)
                .Column(col =>
                {
                    col.Spacing(4);

                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text("Total HT").SemiBold();
                        r.AutoItem().AlignRight().Text($"{totalHT:n2} €").SemiBold();
                    });

                    foreach (var g in groups)
                        col.Item().Row(r =>
                        {
                            r.RelativeItem().Text($"TVA {(g.Taux * 100m):0.##} %");
                            r.AutoItem().AlignRight().Text($"{(decimal)g.TVA:n2} €");
                        });

                    col.Item().LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten2);

                    col.Item().Row(r =>
                    {
                        r.RelativeItem().Text("Total TTC").Bold();
                        r.AutoItem().AlignRight().Text($"{totalTTC:n2} €").Bold();
                    });
                });
        }

        private static void ComposePaymentBox(IContainer container, CompanyOptions c)
        {
            container.Padding(10)
                .Border(0.6f).BorderColor(Colors.Grey.Lighten2)
                .DefaultTextStyle(s => s.WrapAnywhere())
                .Column(col =>
                {
                    col.Spacing(3);
                    col.Item().Text("Moyens de paiement:").SemiBold();
                    if (!string.IsNullOrWhiteSpace(c.BankName)) col.Item().Text($"Banque : {c.BankName}");
                    if (!string.IsNullOrWhiteSpace(c.Bic)) col.Item().Text($"SWIFT/BIC : {c.Bic}");
                    if (!string.IsNullOrWhiteSpace(c.Iban)) col.Item().Text($"IBAN : {c.Iban}");
                });
        }

        // ================== internes simples ==================

        internal class CompanyOptions
        {
            public string Name { get; init; } = "CAPITAL CONSEIL & TECHNOLOGIE";
            public string AddressLine1 { get; init; } = "60 rue François 1er";
            public string AddressLine2 { get; init; } = "75008 PARIS";
            public string Siret { get; init; } = "93441780900019";
            public string OperationType { get; init; } = "Prestation de services";
            public string BankName { get; init; } = "SOCIETE GENERALE";
            public string Bic { get; init; } = "SOGEFRPP";
            public string Iban { get; init; } = "FR76 3000 3037 2000 0207 6583 781";

            // ✅ chemin du logo (aucun DI nécessaire)
            public string? LogoPath { get; init; } =
                Path.Combine(AppContext.BaseDirectory, "wwwroot", "images", "logo-entreprise.png");
        }


        internal class ClientCard
        {
            public string? RaisonSociale { get; set; }
            public string? Adresse { get; set; }
            public string? Ville { get; set; }
            public string? CodePostal { get; set; }
            public string? Telephone { get; set; }
            public string? Email { get; set; }
            public string? Siret { get; set; }

            public static ClientCard FromJson(JsonDocument? doc)
            {
                var c = new ClientCard();
                if (doc is null) return c;

                var root = doc.RootElement;
                string Read(params string[] names)
                {
                    foreach (var n in names)
                        if (root.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String)
                            return v.GetString() ?? "";
                    return "";
                }

                c.RaisonSociale = Read("Nom", "RaisonSociale", "Dénomination", "Denomination");
                c.Adresse = Read("Adresse", "Address", "Rue");
                c.Ville = Read("Ville", "City");
                c.CodePostal = Read("CodePostal", "CP", "PostalCode", "Zip");
                c.Telephone = Read("Telephone", "Phone");
                c.Email = Read("Email", "Mail");
                c.Siret = Read("Siret", "SIREN", "SIRET");

                return c;
            }
        }

        internal sealed class VendorApiDto
        {
            public int Id { get; set; }
            public JsonDocument? DonneesJson { get; set; }
        }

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
}
