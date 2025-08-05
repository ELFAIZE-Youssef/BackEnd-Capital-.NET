using System;

public class Contrat
{
    public int Id { get; set; }

    public int? ClientProfilId { get; set; }

    public int? FournisseurId { get; set; }

    public string Type { get; set; } = string.Empty;

    public DateTime DateDebut { get; set; }     
    public DateTime? DateFin { get; set; }

    public string? CheminFichier { get; set; } = string.Empty;

    public string Contenu { get; set; } = string.Empty;

    public DateTime DateCreation { get; set; } = DateTime.UtcNow;
}
