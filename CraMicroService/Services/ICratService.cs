using CraMicroService.Models;
using System.Collections.Generic;

public interface ICratService
{
    List<Crat> GenererCrats(DateTime dateDebut, int dureeEnJours, long affectationId);
    List<CratJour> GenererJoursPourCrat(Crat crat);
}
