namespace FacturationMS.DTOs
{
    public record CraJourDto(
        long Id,       // correspond à CratJours.Id
        long CratId,   // FK vers Crats.Id
        DateTime Date,
        bool Am,
        bool Pm,
        string? JourSemaine   // nullable si vous ne garantissez pas qu’il y ait toujours une valeur
    );
}
