namespace ProfilMS.Services;

using Microsoft.EntityFrameworkCore;
using ProfilMS.Data;
using ProfilMS.Models;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;


public record MatchResultDto(int ProfileId, string DisplayName, double Score, string Reason, string[] MatchedSkills);

public class ProfileMatchingService
{
    private readonly ApplicationDbContext _ctx;
    private readonly HttpClient _http;

   
    public ProfileMatchingService(ApplicationDbContext ctx, IHttpClientFactory httpFactory)
    {
        _ctx = ctx;
        _http = httpFactory.CreateClient("ollama");
    }


    public async Task<List<MatchResultDto>> MatchAsync(string offerText, int topK, CancellationToken ct)
    {
        // 1) SELECT (EF Core fait le SELECT * FROM Profil ... LIMIT N)
        var profils = await _ctx.Profils.AsNoTracking()
            .OrderBy(p => p.Id)
            .Take(50) // ← augmente après test (100/150)
            .ToListAsync(ct);

        var normalized = profils.Select(Normalize).ToList();

        // 2) Prompt + appel Ollama avec timeout court
        var prompt = BuildPrompt(offerText, normalized);

        List<MatchResultDto> results = new();
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(20)); // ← on coupe court si c’est lent

            var json = await CallOllamaGenerateAsync("mistral", prompt, cts.Token);

            var temps = System.Text.Json.JsonSerializer.Deserialize<List<Temp>>(json) ?? new();
            var byId = normalized.ToDictionary(n => n.Id);

            results = temps
                .Where(t => byId.ContainsKey(t.profileId))
                .Select(t => new MatchResultDto(
                    t.profileId,
                    byId[t.profileId].DisplayName,
                    Math.Clamp(t.score, 0, 1),
                    string.IsNullOrWhiteSpace(t.reason) ? "Match IA." : t.reason!,
                    t.matchedSkills ?? Array.Empty<string>()))
                .OrderByDescending(r => r.Score)
                .Take(topK)
                .ToList();
        }
        catch
        {
            // on tombera sur le fallback
        }

        // 3) Fallback si IA vide / timeout
        if (results.Count == 0)
            results = FallbackKeyword(offerText, normalized, topK);

        // 4) sécurité : s’il reste vide, renvoyer au moins les 5 premiers
        //if (results.Count == 0)
        //results = normalized
        //.Select(p => new MatchResultDto(p.Id, p.DisplayName, 0.05, "Par défaut (aucun mot-clé).", Array.Empty<string>()))
        //.Take(Math.Min(topK, Math.Min(5, normalized.Count)))
        //.ToList();

        return results;
    }



    // ---------- Helpers ----------
    private static double Clamp01(double v) => v < 0 ? 0 : (v > 1 ? 1 : v);
    private record Temp(int profileId, double score, string? reason, string[]? matchedSkills);

    private record Normalized(int Id, string DisplayName, string? City, string[] Skills, string[] Languages, string CvText);

    // dans ProfileMatchingService
    private static Normalized Normalize(Profil p)
    {
        string display = $"Profil #{p.Id}";
        string? city = null;
        var skills = new List<string>();
        var langs = new List<string>();

        if (p.DonneesJson is not null)
        {
            var root = p.DonneesJson.RootElement;

            // helpers locaux
            static string S(JsonElement root, string k) =>
                root.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.String
                    ? (el.GetString() ?? "").Trim()
                    : "";

            static IEnumerable<string> Arr(JsonElement root, string k) =>
                root.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.Array
                    ? el.EnumerateArray()
                         .Where(x => x.ValueKind == JsonValueKind.String)
                         .Select(x => (x.GetString() ?? "").Trim())
                    : Enumerable.Empty<string>();

            static string Trunc(string s, int max) => s.Length <= max ? s : s[..max] + "…";
            static IEnumerable<string> SafeArr(JsonElement root, string k) =>
                root.TryGetProperty(k, out var el) && el.ValueKind == JsonValueKind.Array
                    ? el.EnumerateArray()
                         .Where(x => x.ValueKind == JsonValueKind.String)
                         .Select(x => (x.GetString() ?? "").Trim())
                    : Enumerable.Empty<string>();

            var prenom = S(root, "prenom");
            var nom = S(root, "nom");
            if (!string.IsNullOrWhiteSpace(prenom + nom)) display = $"{prenom} {nom}".Trim();

            city = S(root, "ville");

            skills.AddRange(Arr(root, "competences").Select(s => s.ToLowerInvariant()).Where(s => s != ""));
            langs.AddRange(Arr(root, "langues").Select(s => s.ToLowerInvariant()).Where(s => s != ""));

            // --- compression Exp / Edu ---
            var expShort = SafeArr(root, "experiences").Take(5).Select(x => Trunc(x, 100));
            var eduShort = SafeArr(root, "formations").Take(5).Select(x => Trunc(x, 100));

            var expText = string.Join(" | ", expShort);
            var eduText = string.Join(" | ", eduShort);

            var cvText =
                $"{display} {city} | skills: {string.Join(", ", skills)} | languages: {string.Join(", ", langs)}" +
                (string.IsNullOrWhiteSpace(expText) ? "" : $" | Exp: {expText}") +
                (string.IsNullOrWhiteSpace(eduText) ? "" : $" | Edu: {eduText}");

            return new Normalized(
                p.Id, display, city,
                skills.Distinct().ToArray(),
                langs.Distinct().ToArray(),
                cvText
            );
        }

        // si DonneesJson est null
        var cv = $"{display} {city}";
        return new Normalized(p.Id, display, city, Array.Empty<string>(), Array.Empty<string>(), cv);
    }

    private static string BuildPrompt(string offerText, IEnumerable<Normalized> profiles)
    {
        var sb = new StringBuilder();
        sb.AppendLine("""
Tu es un moteur de matching de CV.
À partir d'une OFFRE et d'une liste de PROFILS (JSONL), renvoie STRICTEMENT un JSON valide:
[
  {"profileId": <int>, "score": <float 0..1>, "reason": "<FR court>", "matchedSkills": ["php","symfony"]}
]

Barème de score:
- +0.45 comp. EXACTE dans "skills" (php, symfony, docker, ci/cd, devops, sql, javascript, java…).
- +0.25 comp. VOISINE/TRANSFÉRABLE (php↔laravel/symfony; docker↔containers; ci/cd↔pipelines/jenkins/gitlab ci/github actions; sql↔mysql/postgresql; javascript↔nodejs/typescript; java↔spring).
- +0.10 si trouvée dans "text" (Exp/Edu).
- -0.10 si hors sujet. Borne finale 0..1.

Contraintes:
- Trie par score décroissant.
- Renvoie AU MOINS 5 résultats si ≥5 profils fournis; sinon retourne tous.
- Si aucun exact, renvoie quand même les meilleurs approximatifs (scores 0.1–0.3).
- Ne renvoie QUE le JSON demandé.

Offer:
""");
        sb.AppendLine(offerText.Trim());
        sb.AppendLine();
        sb.AppendLine("Profiles (JSONL):");

        foreach (var p in profiles)
        {
            var obj = new
            {
                id = p.Id,
                name = p.DisplayName,
                skills = p.Skills,       // ["php","symfony"]
                languages = p.Languages, // ["fr","en"]
                text = p.CvText          // Exp/Edu compressés
            };
            sb.AppendLine(System.Text.Json.JsonSerializer.Serialize(obj));
        }
        return sb.ToString();
    }


    private async Task<string> CallOllamaGenerateAsync(string model, string prompt, CancellationToken ct)
    {
        var payload = new
        {
            model = model,
            prompt = prompt,
            stream = false,
            format = "json",
            options = new { temperature = 0.1, num_ctx = 8192 }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "api/generate")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };

        using var resp = await _http.SendAsync(req, ct);
        resp.EnsureSuccessStatusCode();

        var body = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonSerializer.Deserialize<JsonDocument>(body)!;
        return doc.RootElement.GetProperty("response").GetString() ?? "[]";
    }

    private static List<MatchResultDto> FallbackKeyword(string offerText, List<Normalized> profiles, int topK)
    {
        // 1) tokens de l’offre
        var tokens = TokenizeOffer(offerText);

        // 2) on ne garde que les “skills cœur” (liste extensible)
        var known = new HashSet<string>(new[]
        {
        "php","symfony","laravel","docker","kubernetes","k8s","cicd","jenkins","gitlab","github","actions",
        "sql","mysql","postgresql","mariadb","javascript","nodejs","typescript","java","spring","springboot","devops"
    });

        var core = tokens.Where(t => known.Contains(t)).ToList();
        if (core.Count == 0) return new(); // rien d’exploitable

        // 3) proximités (équivalences simples)
        var prox = new Dictionary<string, string[]>
        {
            ["php"] = new[] { "symfony", "laravel" },
            ["symfony"] = new[] { "php" },
            ["docker"] = new[] { "container", "containers", "kubernetes", "k8s" },
            ["cicd"] = new[] { "pipeline", "pipelines", "jenkins", "gitlab", "github", "actions" },
            ["sql"] = new[] { "mysql", "postgresql", "mariadb" },
            ["javascript"] = new[] { "nodejs", "typescript" },
            ["java"] = new[] { "spring", "springboot" },
            ["devops"] = new[] { "docker", "kubernetes", "cicd", "jenkins" }
        };

        bool HasSkillOrNear(Normalized p, string k)
            => p.Skills.Contains(k) ||
               (prox.TryGetValue(k, out var near) && near.Any(n => p.Skills.Contains(n))) ||
               p.CvText.ToLowerInvariant().Contains(k);

        // 4) scoring + matchedSkills
        List<MatchResultDto> ranked = new();
        foreach (var p in profiles)
        {
            // AND requis : le profil doit couvrir TOUS les core skills
            bool coversAll = core.All(k => HasSkillOrNear(p, k));
            if (!coversAll) continue;

            var direct = core.Where(k => p.Skills.Contains(k)).ToList();
            var near = core.Where(k => !direct.Contains(k) &&
                                prox.TryGetValue(k, out var nearList) &&
                                nearList.Any(n => p.Skills.Contains(n))).ToList();
            var textOnly = core.Where(k => !direct.Contains(k) && !near.Contains(k) &&
                                p.CvText.ToLowerInvariant().Contains(k)).ToList();

            double score = direct.Count * 0.5 + near.Count * 0.3 + textOnly.Count * 0.15;
            score = Math.Clamp(score, 0, 1);

            var matched = direct.Concat(near).Concat(textOnly).Distinct().ToArray();
            ranked.Add(new MatchResultDto(p.Id, p.DisplayName, score,
                $"Mots-clés: {string.Join(", ", matched)}", matched));
        }

        // 5) si peu de résultats stricts, on AJOUTE des "proches" (OR)
        int minResults = Math.Min(topK, 5); // vise au moins 5 résultats si possible
        if (ranked.Count < minResults)
        {
            foreach (var p in profiles)
            {
                // saute ceux déjà pris en strict
                if (ranked.Any(x => x.ProfileId == p.Id)) continue;

                // recalcul local pour ce profil
                var direct = core.Where(k => p.Skills.Contains(k)).ToList();
                var near = core.Where(k => !direct.Contains(k) &&
                                    prox.TryGetValue(k, out var nearList) &&
                                    nearList.Any(n => p.Skills.Contains(n))).ToList();
                var textOnly = core.Where(k => !direct.Contains(k) && !near.Contains(k) &&
                                    p.CvText.ToLowerInvariant().Contains(k)).ToList();

                var hits = direct.Concat(near).Concat(textOnly).Distinct().ToList();
                if (hits.Count == 0) continue;

                // score "light" pour l'approximatif
                double score = direct.Count * 0.35 + near.Count * 0.25 + textOnly.Count * 0.10;
                score = Math.Clamp(score, 0, 1);

                // utile pour l'info-bulle (manques affichables dans ton "i")
                var missing = core.Except(hits).ToArray();
                var reason = missing.Length == 0
                    ? $"Approximatif: {string.Join(", ", hits)}"
                    : $"Approximatif: {string.Join(", ", hits)} (manque: {string.Join(", ", missing)})";

                ranked.Add(new MatchResultDto(
                    p.Id, p.DisplayName, score, reason, hits.ToArray()
                ));

                if (ranked.Count >= topK) break; // stop si on a assez
            }
        }

        // dédoublonnage, tri, coupe
        return ranked
            .GroupBy(r => r.ProfileId)
            .Select(g => g.OrderByDescending(x => x.Score).First())
            .OrderByDescending(x => x.Score)
            .Take(topK)
            .ToList();

    }

    private static List<string> TokenizeOffer(string offerText)
    {
        if (string.IsNullOrWhiteSpace(offerText)) return new();
        var s = offerText.ToLowerInvariant()
            .Replace("php/symfony", "php symfony")
            .Replace("ci/cd", "cicd")
            .Replace("dev-ops", "devops");

        var raw = Regex.Matches(s, @"[a-z0-9\p{L}\+\#\.\-/]{2,}")
                       .Select(m => m.Value)
                       .ToList();

        var tokens = new List<string>();
        foreach (var t in raw)
        {
            tokens.Add(t);
            if (t.Contains('/')) tokens.AddRange(t.Split('/', StringSplitOptions.RemoveEmptyEntries));
            if (t.Contains('-')) tokens.AddRange(t.Split('-', StringSplitOptions.RemoveEmptyEntries));
        }

        return tokens.Select(x => x.Trim())
                     .Where(x => x.Length >= 2)
                     .Distinct()
                     .ToList();
    }



}
