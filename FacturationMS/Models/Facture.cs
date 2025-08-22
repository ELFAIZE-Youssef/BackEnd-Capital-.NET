// Models/Facture.cs
using CraMicroService.Migrations;
using FacturationMS.Models;
using CraMicroService.Models;

public class Facture
{
    public Guid Id { get; set; }

    // ← Passez CraId de Guid à long
    public long CraId { get; set; }

    // ← Passez ClientId de Guid à int
    public int ClientId { get; set; }

    public string Numero { get; set; } = null!;
    public DateTime DateEmission { get; set; }
    public DateTime DateEcheance { get; set; }
    public bool EstPaye { get; set; }
    public bool EstSigner { get; set; }


    // navigation vers les lignes
    public ICollection<LigneFacture> Lignes { get; set; } = new List<LigneFacture>();
}

