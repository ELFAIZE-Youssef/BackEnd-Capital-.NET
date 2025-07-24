// Models/CvData.cs
using System.Text.Json.Serialization;

namespace ProfilMS.Models;

public class CvData
{
    public string Prenom { get; set; } = string.Empty;
    public string Nom { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Ville { get; set; } = string.Empty;
    public List<string> Competences { get; set; } = new();
    public List<Experience> Experiences { get; set; } = new();
    public List<Formation> Formations { get; set; } = new();

    [JsonConverter(typeof(LanguesFlexibleConverter))]
    public List<Langue> Langues { get; set; } = new();

    public List<string> CentresInteret { get; set; } = new();
    [JsonIgnore]
    public byte[]? Photo { get; set; }
}

public class Experience
{
    public string Poste { get; set; } = string.Empty;

    public string? Entreprise { get; set; }
    public string? Lieu { get; set; }         
    public string? Description { get; set; }   
    public string? Debut { get; set; }
    public string? Fin { get; set; }
}

public class Formation
{
    public string Ecole { get; set; } = string.Empty;
    public string Diplome { get; set; } = string.Empty;
    public string Annee { get; set; } = string.Empty;
}

public class Langue
{
    public string Nom { get; set; } = string.Empty;
    public string? Niveau { get; set; }
}
