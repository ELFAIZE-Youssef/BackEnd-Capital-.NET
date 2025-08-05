using DinkToPdf;
using DinkToPdf.Contracts;

namespace ContratMS.Services
{
    public class PdfService : IPdfService
    {
        private readonly IConverter _converter;

        public PdfService(IConverter converter)
        {
            _converter = converter;
        }

        public byte[] ConvertHtmlToPdf(string html)
        {
            throw new NotImplementedException();
        }

        public byte[] GenererPdf(string html)
        {
            var doc = new HtmlToPdfDocument
            {
                GlobalSettings = new GlobalSettings
                {
                    PaperSize = PaperKind.A4,
                    Orientation = Orientation.Portrait,
                    Margins = new MarginSettings { Top = 20, Bottom = 25 },
                    DocumentTitle = "Contrat de prestation",
                    DPI = 300
                },
                Objects = {
            new ObjectSettings
            {
                PagesCount = true,
                HtmlContent = html,
                WebSettings = {
                    DefaultEncoding = "utf-8"
                },
               FooterSettings = new FooterSettings
{
                FontSize = 9,
                Line = true,
                Spacing = 5,
                Center = "Capital Conseil & Technologie - SIREN 821 069 960 - 4 Rue du Docteur Pesque, 93300 Aubervillies - Page [page] de [toPage]"
}

            }
        }
            };

            return _converter.Convert(doc);
        }
    }
}
