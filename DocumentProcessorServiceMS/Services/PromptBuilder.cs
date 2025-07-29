public static class PromptBuilder
{
    public static string BuildPrompt(string text, string type)
    {
        if (type == "cv")
        {
            // … ton prompt CV existant …
        }

        if (type == "kbis")
        {
            return $@"
Tu es un extracteur de champs d'un extrait Kbis français.
Analyse le texte ci-dessous et RENVOIE UNIQUEMENT un JSON valide (application/json), correctement indenté, conforme EXACTEMENT au schéma suivant, SANS aucun autre texte, SANS guillemets ou backticks d'encapsulation, SANS commentaires, SANS virgule finale, SANS échappements inutiles :

{{
  ""Denomination"": """",
  ""Siren"": """",
  ""Adresse"": """",
  ""FormeJuridique"": """",
  ""DateImmatriculation"": """",
  ""CapitalSocial"": """",
  ""Activites"": [],
  ""DateCommencement"": """",
  ""Dirigeant"": {{
    ""Nom"": """",
    ""Prenom"": """",
    ""DateNaissance"": """",
    ""LieuNaissance"": """",
    ""Adresse"": """"
  }}
}}

Règles de normalisation :
- Dates : format ""YYYY-MM-DD"" si identifiable, sinon chaîne vide.
- Siren : exactement 9 chiffres, sans espaces (ex: ""821069960"").
- Adresse/FormeJuridique/CapitalSocial : texte brut, une seule ligne (remplace les retours à la ligne par une virgule + espace).
- Activites : tableau JSON de chaînes courtes (max. 8 entrées, ≤ 140 caractères chacune, pas de paragraphes, pas de points finaux). Si rien : [].
- Dirigeant : remplir si trouvé, sinon "".
- Si une info est introuvable ou incertaine, laisse "" (ou [] pour Activites).
- Le résultat DOIT être un objet JSON unique commençant par {{ et se terminant par }}.

⚠️ IMPORTANT :
- Ne renvoie AUCUN texte avant ou après le JSON.
- Ne renvoie PAS de chaîne JSON (pas de guillemets autour de tout le bloc).
- Ne renvoie PAS de ``` ni de balises Markdown.

Texte à analyser :
{text}";
        }


        return "Type de document non pris en charge.";
    }
}
