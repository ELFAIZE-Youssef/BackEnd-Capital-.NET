using CraMicroService.Models;
using System;
using System.Collections.Generic;

public class CratService : ICratService
{
    public List<Crat> GenererCrats(DateTime dateDebut, int dureeEnJours, long affectationId)
    {
        var crats = new List<Crat>();
        var currentDate = dateDebut;
        var joursRestants = dureeEnJours;

        while (joursRestants > 0)
        {
            var moisActuel = new DateTime(currentDate.Year, currentDate.Month, 1);
            var joursDuMois = DateTime.DaysInMonth(currentDate.Year, currentDate.Month);

            // nombre de jours disponibles dans le mois à partir de currentDate
            var joursDisponiblesDansMois = joursDuMois - currentDate.Day + 1;

            // on ne dépasse ni les jours du mois ni les jours restants
            var joursAUtiliser = Math.Min(joursDisponiblesDansMois, joursRestants);

            crats.Add(new Crat
            {
                AffectationId = affectationId,
                Mois = moisActuel,
                NombreJours = joursAUtiliser
            });

            joursRestants -= joursAUtiliser;
            currentDate = currentDate.AddMonths(1);
            currentDate = new DateTime(currentDate.Year, currentDate.Month, 1); // début du mois suivant
        }

        return crats;
    }
    public List<CratJour> GenererJoursPourCrat(Crat crat)
    {
        var jours = new List<CratJour>();
        int joursDansMois = DateTime.DaysInMonth(crat.Mois.Year, crat.Mois.Month);

        for (int i = 1; i <= joursDansMois; i++)
        {
            var date = new DateTime(crat.Mois.Year, crat.Mois.Month, i);
            var jourSemaine = date.ToString("dddd", new System.Globalization.CultureInfo("fr-FR")); // ex: "lundi"

            jours.Add(new CratJour
            {
                CratId = crat.Id,  // Important : lier au Crat
                Date = date,
                JourSemaine = char.ToUpper(jourSemaine[0]) + jourSemaine.Substring(1),
                Am = false,
                Pm = false
            });
        }

        return jours;
    }

}
