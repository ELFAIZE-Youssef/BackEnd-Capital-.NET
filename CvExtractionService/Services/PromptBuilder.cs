public static class PromptBuilder
{
    public static string BuildPrompt(string text, string type)
    {
        if (type == "cv")
        {
            return $@"
Tu es un assistant RH. Analyse le texte suivant d'un CV et retourne un JSON bien structuré, lisible et correctement indenté, avec des champs séparés comme ci-dessous :

{{
  ""prenom"": """",
  ""nom"": """",
  ""email"": """",
  ""telephone"": """",
  ""ville"": """",
  ""competences"": [],
  ""langues"": [],
  ""experiences"": [
    {{
      ""poste"": """",
      ""lieu"": """",
      ""debut"": """",
      ""fin"": """",
      ""description"": """"
    }}
  ],
  ""formations"": [
    {{
      ""titre"": """",
      ""institution"": """",
      ""annee"": """"
    }}
  ],
  ""centresInteret"": []
}}

Le résultat doit être retourné au format JSON bien indenté (avec des sauts de ligne et espaces pour une bonne lisibilité).

Texte à analyser :
{text}";
        }

        return "Type de document non pris en charge.";
    }
}
