namespace FacturationMS.DTOs
{
    public record LineInputDto(
        string Description,
        decimal PrixUnitaire,
        decimal? PrixFournisseur = null
    );
}
