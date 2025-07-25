using System;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ProfilMS.Models;
// Alias pour lever l'ambiguïté avec System.ComponentModel.IContainer
using QContainer = QuestPDF.Infrastructure.IContainer;

public interface ICvPdfRenderer
{
    byte[] Render(CvData m, string template = "enterprise", string lang = "fr");
}

public class CvPdfRenderer : ICvPdfRenderer
{
    public byte[] Render(CvData m, string template = "enterprise", string lang = "fr")
    {
        QuestPDF.Settings.License = LicenseType.Community;
        string T(string fr, string en) => lang == "fr" ? fr : en;

        // ===== Palette =====
        var brand = Colors.Indigo.Medium;
        var brandDark = Colors.Indigo.Darken2;
        var brandSoft = Colors.Indigo.Lighten5;
        var ink = Colors.Grey.Darken4;
        var muted = Colors.Grey.Darken1;
        var line = Colors.Grey.Lighten3;
        var chipBg = Colors.Grey.Lighten4;

        // ===== Logo d'entreprise =====
        byte[]? companyLogo = LoadCompanyLogo();

        return Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(ink));

                // ===== 2 colonnes =====
                page.Content().Row(row =>
                {
                    row.ConstantItem(190).Element(LeftColumn);   // gauche (photo + sections)
                    row.RelativeItem().Element(RightColumn);     // droite (entête + sections)
                });

                // ===== Footer =====
                page.Footer().AlignCenter().Text(t =>
                {
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });

                // =================== Composants ===================

                // Gauche
                void LeftColumn(QContainer container)
                {
                    container.Column(col =>
                    {
                        // PHOTO : largeur max (pas de Height)
                        var photoBytes = m?.GetType().GetProperty("Photo")?.GetValue(m) as byte[];
                        if (photoBytes != null && photoBytes.Length > 0)
                        {
                            col.Item().AlignCenter().Element(box =>
                            {
                                box.MaxWidth(180)
                                   .Border(1).BorderColor(line)
                                   .Padding(4)
                                   .Image(photoBytes); // (ne rien chaîner après)
                            });
                        }

                        col.Item().Height(10);

                        // COMPÉTENCES
                        SectionHeader(col, T("COMPÉTENCES", "SKILLS"), icon: "🧩");
                        col.Item().PaddingTop(6).Element(e =>
                        {
                            var items = m?.Competences?.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray()
                                        ?? Array.Empty<string>();
                            TagRow(e, items);
                        });

                        // LANGUES
                        if (m?.Langues != null && m.Langues.Any())
                        {
                            SectionHeader(col, T("LANGUES", "LANGUAGES"), icon: "🌐");
                            col.Item().PaddingTop(6).Stack(st =>
                            {
                                foreach (var l in m.Langues)
                                {
                                    if (l == null) continue;
                                    var text = string.IsNullOrWhiteSpace(l.Niveau) ? l.Nom : $"{l.Nom} — {l.Niveau}";
                                    if (!string.IsNullOrWhiteSpace(text))
                                        st.Item().Text(text);
                                }
                            });
                        }

                        // LOISIRS / INTÉRÊTS
                        if (m?.CentresInteret != null && m.CentresInteret.Any(x => !string.IsNullOrWhiteSpace(x)))
                        {
                            SectionHeader(col, T("LOISIRS", "INTERESTS"), icon: "🎯");
                            col.Item().PaddingTop(6).Element(e =>
                            {
                                var interests = m.CentresInteret.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
                                BulletList(e, interests);
                            });
                        }
                    });
                }

                // Droite
                void RightColumn(QContainer container)
                {
                    container.Column(col =>
                    {
                        // ENTÊTE : nom + contacts à gauche, logo + entreprise à droite
                        col.Item().Border(1).BorderColor(line).Background(brandSoft).Padding(14).Row(r =>
                        {
                            // --- Bloc gauche : Nom + (tél, email, ville) empilés sous le nom
                            r.RelativeItem().Column(c =>
                            {
                                c.Item().Text($"{(m?.Nom ?? "").ToUpper()} {(m?.Prenom ?? "").ToUpper()}".Trim())
                                    .FontSize(20).SemiBold().FontColor(brand);

                                // espace fin
                                c.Item().Height(4);

                                void ContactL(string icon, string? text)
                                {
                                    if (string.IsNullOrWhiteSpace(text)) return;
                                    c.Item().Row(rr =>
                                    {
                                        rr.ConstantItem(14).AlignMiddle().Text(icon).FontColor(brandDark);
                                        rr.RelativeItem().AlignMiddle().Text(text).FontSize(9);
                                    });
                                }

                                ContactL("☎", m?.Telephone);
                                ContactL("✉", m?.Email);
                                ContactL("📍", m?.Ville);
                            });

                            // --- Bloc droit : logo (plus grand) + nom de l’entreprise
                            // MaxWidth borne la largeur pour que le nom à gauche garde de l'espace
                            r.AutoItem().Element(e => e.MaxWidth(220)).AlignRight().Column(rc =>
                            {
                                if (companyLogo != null && companyLogo.Length > 0)
                                {
                                    rc.Item().AlignRight()
                                        .Width(140)            // ← LOGO AGRANDI (ajuste 140–160 si tu veux)
                                        .Image(companyLogo);
                                    rc.Item().Height(8);
                                }

                                rc.Item().AlignRight()
                                  .Text("Capital Conseil & Technologie")
                                  .FontSize(10)
                                  .SemiBold()
                                  .FontColor(brandDark);
                            });
                        });

                        // EXPÉRIENCES
                        SectionHeader(col, T("EXPÉRIENCES", "EXPERIENCE"), icon: "💼", top: 14);
                        if (m?.Experiences != null && m.Experiences.Any())
                        {
                            foreach (var e in m.Experiences)
                            {
                                if (e == null) continue;

                                col.Item().PaddingVertical(8).Column(sec =>
                                {
                                    var org = !string.IsNullOrWhiteSpace(e.Entreprise) ? e.Entreprise
                                             : (!string.IsNullOrWhiteSpace(e.Lieu) ? e.Lieu : null);

                                    var head = string.IsNullOrWhiteSpace(org) ? e.Poste : $"{e.Poste} — {org}";
                                    if (!string.IsNullOrWhiteSpace(head))
                                        sec.Item().Text(head).SemiBold();

                                    var dates = string.Join(" – ", new[] { e.Debut, e.Fin }
                                        .Where(x => !string.IsNullOrWhiteSpace(x)));
                                    if (!string.IsNullOrWhiteSpace(dates))
                                        sec.Item().Text(dates).FontColor(muted);

                                    if (!string.IsNullOrWhiteSpace(e.Description))
                                        sec.Item().Text(e.Description);
                                });

                                col.Item().LineHorizontal(0.6f).LineColor(line);
                            }
                        }
                        else
                        {
                            col.Item().PaddingTop(6).Text("—").FontColor(muted);
                        }

                        // ÉDUCATION
                        if (m?.Formations != null && m.Formations.Any())
                        {
                            SectionHeader(col, T("ÉDUCATION", "EDUCATION"), icon: "🎓");
                            foreach (var f in m.Formations)
                            {
                                if (f == null) continue;
                                col.Item().PaddingVertical(6).Column(sec =>
                                {
                                    if (!string.IsNullOrWhiteSpace(f.Diplome))
                                        sec.Item().Text(f.Diplome).SemiBold();

                                    var l2 = string.Join(" — ", new[] { f.Ecole, f.Annee }
                                        .Where(x => !string.IsNullOrWhiteSpace(x)));
                                    if (!string.IsNullOrWhiteSpace(l2))
                                        sec.Item().Text(l2).FontColor(muted);
                                });
                            }
                        }
                    });
                }

                // ---- Helpers
                void SectionHeader(ColumnDescriptor col, string title, string icon = "■", bool underline = true, float top = 10f)
                {
                    col.Item().PaddingTop(top).Column(c =>
                    {
                        c.Item().Row(r =>
                        {
                            r.AutoItem().Text(icon).FontColor(brandDark);
                            r.AutoItem().PaddingLeft(6).Text(title).FontSize(12).SemiBold().FontColor(brandDark);
                        });
                        if (underline)
                            c.Item().PaddingTop(6).LineHorizontal(0.8f).LineColor(line);
                    });
                }

                void BulletList(QContainer container, string[] items)
                {
                    if (items == null || items.Length == 0) return;
                    container.Stack(st =>
                    {
                        foreach (var it in items.Where(x => !string.IsNullOrWhiteSpace(x)))
                        {
                            st.Item().Row(r =>
                            {
                                r.ConstantItem(8).AlignTop().Text("•").FontColor(brandDark);
                                r.RelativeItem().Text(it);
                            });
                        }
                    });
                }

                // Tags verticaux (1 par ligne) pour éviter tout débordement horizontal
                void TagRow(QContainer container, string[] values)
                {
                    if (values == null || values.Length == 0) return;
                    var arr = values.Where(v => !string.IsNullOrWhiteSpace(v)).ToArray();
                    if (arr.Length == 0) return;

                    container.Stack(st =>
                    {
                        foreach (var v in arr)
                        {
                            st.Item().Element(e =>
                                e.Background(chipBg)
                                 .Border(1).BorderColor(line)
                                 .PaddingVertical(4).PaddingHorizontal(8)
                                 .Text(v)
                            );
                            st.Item().Height(3);
                        }
                    });
                }
            });
        }).GeneratePdf();
    }

    // ========= Utilitaires =========
    private static byte[]? LoadCompanyLogo()
    {
        try
        {
            // 1) Variable d'env prioritaire
            var envPath = Environment.GetEnvironmentVariable("BRAND_LOGO_PATH");
            if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
                return File.ReadAllBytes(envPath);

            // 2) Chemin standard : wwwroot/img/logo.png
            var p1 = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "img", "logo.png");
            if (File.Exists(p1))
                return File.ReadAllBytes(p1);

            // 3) Fallback : dossier bin
            var p2 = Path.Combine(AppContext.BaseDirectory, "wwwroot", "img", "logo.png");
            if (File.Exists(p2))
                return File.ReadAllBytes(p2);
        }
        catch { /* ignore */ }

        return null;
    }
}
