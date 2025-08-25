namespace FacturationMS.DTOs
{
    public record CraDetailDto(
        long CraId,
        DateTime Mois,
        int AffectationId
    );
}
