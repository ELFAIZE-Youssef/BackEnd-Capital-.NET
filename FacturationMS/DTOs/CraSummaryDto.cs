namespace FacturationMS.DTOs
{
    public record CraSummaryDto(
        long CraId,
        int ClientId,
        DateTime Mois,
        int TotalDemiJours,
        DateTime DateEcheance      
    );
}
