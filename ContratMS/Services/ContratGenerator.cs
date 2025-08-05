using ContratMS.Models;
using System.Text;

namespace ContratMS.Services
{
    public class ContratGenerator : IContratGenerator
    {
        public string GenererContrat(
            List<Article> articles,
            ContratData data,
            InfosSociete clientInfos,
            InfosSociete? fournisseurInfos
        )
        {
            var infosCC = new InfosSociete
            {
                Denomination = "Capital Conseil & Technologie",
                Adresse = "123 Rue de l'Entreprise, Paris",
                Email = "contact@cc-t.fr",
                Dirigeant = new Dirigeant
                {
                    Prenom = "M. Nabil",
                    Nom = "ELOUARDI"
                },
                Telephone = "01 23 45 67 89",
                RC = "RC123456",
                IF = "IF987654",
                Patente = "PT123456",
                CNSS = "CNSS78910"
            };

            var partenaireInfos = data.Type.ToLower() == "client" ? clientInfos : fournisseurInfos;

            var html = new StringBuilder();
            html.Append($@"
<!DOCTYPE html>
<html lang='fr'>
<head>
  <meta charset='UTF-8'>
  <title>Contrat de Prestation de Service</title>
  <style>
    body {{
      font-family: Arial, sans-serif;
      font-size: 12px;
      margin: 2cm 1.5cm 2.5cm 1.5cm;
      line-height: 1.6;
    }}
    header {{
      text-align: center;
      margin-bottom: 30px;
    }}
    h1 {{
      font-size: 18px;
      text-transform: uppercase;
    }}
    h2 {{
      font-size: 14px;
      margin-top: 30px;
    }}
    section {{
      margin-bottom: 20px;
    }}
    table {{
      width: 100%;
      margin-top: 50px;
    }}
    td {{
      vertical-align: top;
    }}
  </style>
</head>
<body>

  <header>
    <h1>CONTRAT DE PRESTATION DE SERVICE INFORMATIQUE</h1>
    <p><strong>N° {DateTime.Now:ddMMyyyyHHmmss}</strong></p>
  </header>

  <section>
    <p><strong>ENTRE</strong><br>
    {infosCC.Denomination}, situé au {infosCC.Adresse}, représenté par {infosCC.Representant}.</p>
  </section>

  <section>
    <p><strong>ET</strong><br>
    {partenaireInfos?.Denomination ?? "-"}, situé au {partenaireInfos?.Adresse ?? "-"}, représenté par {partenaireInfos?.Representant ?? "-"}.</p>
  </section>
");

            // ✅ Articles
            foreach (var article in articles)
            {
                html.Append($@"
  <section>
    <h2>{article.Titre}</h2>
    <p>{article.Contenu}</p>
  </section>");
            }

            // ✅ Signature directement après le dernier article
            html.Append($@"
  <section>
    <p>Fait à Paris, le {DateTime.Now:dd/MM/yyyy}, en 2 originaux dont un remis au client.</p>

    <h3>SIGNATURES</h3>
    <p>(Faire précéder les signatures de la mention <strong>Lu et approuvé. Bon pour accord.</strong>)</p>

    <table>
      <tr>
        <td>LE CLIENT</td>
        <td style='text-align:right;'>LE PRESTATAIRE</td>
      </tr>
    </table>
  </section>

</body>
</html>
");

            return html.ToString();
        }
    }
}
