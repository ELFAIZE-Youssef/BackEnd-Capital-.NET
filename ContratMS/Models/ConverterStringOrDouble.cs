using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

[JsonConverter(typeof(ConverterStringOrDouble))]
public class AmountWithFlexibleParsing
{
    public double CapitalSocial { get; set; }
}

public class ConverterStringOrDouble : JsonConverter<double>
{
    public override double Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            return reader.TokenType switch
            {
                JsonTokenType.Number => reader.GetDouble(),
                JsonTokenType.String => TryParseUniversal(reader.GetString()),
                _ => throw new JsonException("Type de token non supporté pour CapitalSocial.")
            };
        }
        catch (Exception ex)
        {
            throw new JsonException("Erreur de conversion pour CapitalSocial.", ex);
        }
    }

    public override void Write(Utf8JsonWriter writer, double value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);

    // --- Parser "locale-agnostique" ---
    private static double TryParseUniversal(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return 0d;

        // Normaliser espaces (y compris insécables)
        string s = input
            .Replace('\u00A0', ' ')  // NBSP
            .Replace('\u202F', ' '); // NNBSP

        // Détecter négatif via parenthèses "(...)" à la comptable
        bool negative = false;
        if (Regex.IsMatch(s, @"^\s*\(.*\)\s*$"))
        {
            negative = true;
            s = s.Trim();
            s = s[1..^1]; // retire '(' et ')'
        }

        // Conserver uniquement chiffres, séparateurs communs et signes +/-
        // (supprime unités et symboles: EUR, Euros, €, $, etc.)
        s = Regex.Replace(s, @"[^\d.,'\s_\-+]", "");

        // Retirer les + (on garde -)
        s = s.Replace("+", "");

        // Compacter les espaces multiples
        s = Regex.Replace(s, @"\s+", " ").Trim();

        if (string.IsNullOrEmpty(s))
            throw new JsonException($"Impossible de parser la valeur '{input}' comme double.");

        // Remplacer les underscores par espace (séparateur visuel)
        s = s.Replace("_", " ");

        // Déterminer le séparateur décimal
        // Règles :
        //  1) Si ',' et '.' présents -> celui le plus à droite est le décimal.
        //  2) Sinon s'il n'y a qu'un seul des deux :
        //      - un seul séparateur avec 1-2 chiffres après => décimal
        //      - sinon s'il y a 3 chiffres après et >=4 avant => probablement millier
        //      - sinon : décimal si <=2 chiffres après, sinon millier
        string onlyDigits = Regex.Replace(s, @"\D", "");
        if (onlyDigits.Length == 0)
            throw new JsonException($"Impossible de parser la valeur '{input}' comme double.");

        bool hasComma = s.Contains(',');
        bool hasDot = s.Contains('.');

        char? decimalSep = null;

        if (hasComma && hasDot)
        {
            int lastComma = s.LastIndexOf(',');
            int lastDot = s.LastIndexOf('.');
            decimalSep = lastComma > lastDot ? ',' : '.';
        }
        else if (hasComma ^ hasDot)
        {
            char sep = hasComma ? ',' : '.';
            int idx = s.LastIndexOf(sep);
            int digitsAfter = CountDigitsAfter(s, idx);
            int digitsBefore = CountDigitsBefore(s, idx);
            int occurrences = CountOccurrences(s, sep);

            if (occurrences > 1)
            {
                // Beaucoup de chances que ce soit des milliers (ex: "1,234,567")
                decimalSep = null; // pas de décimales explicites -> entier
            }
            else
            {
                if (digitsAfter >= 1 && digitsAfter <= 2)
                    decimalSep = sep;          // ex: "12,3" / "12,34" -> décimal
                else if (digitsAfter == 3 && digitsBefore >= 4)
                    decimalSep = null;         // ex: "12,345" -> millier
                else if (digitsAfter == 0)
                    decimalSep = null;         // ex: "12," -> probablement millier mal formé -> ignore
                else
                    decimalSep = sep;          // par défaut : décimal
            }
        }
        else
        {
            // Ni virgule ni point : soit juste des espaces/apostrophes comme milliers
            decimalSep = null;
        }

        // Tous les séparateurs de milliers possibles à supprimer
        // espace, apostrophe, fine space, etc.
        s = s.Replace(" ", "").Replace("'", "");

        if (decimalSep == null)
        {
            // Supprimer virgules & points (considérés milliers)
            s = s.Replace(",", "").Replace(".", "");
        }
        else
        {
            // L'autre séparateur est considéré millier -> on le supprime
            if (decimalSep == ',')
            {
                s = s.Replace(".", "");
                // Remplacer décimal par point pour InvariantCulture
                int last = s.LastIndexOf(',');
                if (last >= 0) s = ReplaceAt(s, last, '.');
                s = s.Replace(",", ""); // s'il en reste par erreur
            }
            else // decimalSep == '.'
            {
                s = s.Replace(",", "");
                // Rien à faire pour le décimal (déjà '.')
            }
        }

        // Gérer le signe négatif
        if (negative || Regex.IsMatch(input, @"^\s*-\s*"))
            s = "-" + s.Replace("-", ""); // garantir un seul '-'

        // Parser
        if (double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out double result))
            return result;

        // Dernier recours : tenter en decimal puis caster
        if (decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal dec))
            return (double)dec;

        throw new JsonException($"Impossible de parser la valeur '{input}' comme double.");
    }

    // --- Helpers ---
    private static int CountDigitsAfter(string s, int idx)
    {
        int count = 0;
        for (int i = idx + 1; i < s.Length; i++)
            if (char.IsDigit(s[i])) count++;
        return count;
    }

    private static int CountDigitsBefore(string s, int idx)
    {
        int count = 0;
        for (int i = idx - 1; i >= 0; i--)
            if (char.IsDigit(s[i])) count++;
        return count;
    }

    private static int CountOccurrences(string s, char c)
    {
        int count = 0;
        foreach (var ch in s) if (ch == c) count++;
        return count;
    }

    private static string ReplaceAt(string s, int index, char c)
        => s.Substring(0, index) + c + s[(index + 1)..];
}
