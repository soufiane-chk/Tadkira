using Billetterie.Web.Models;

namespace Billetterie.Web.Services;

/// <summary>Icône Bootstrap Icons associée à chaque catégorie d'événement.</summary>
public static class CarteHelper
{
    // Illustrations locales de démonstration, sans écraser les affiches téléversées.
    public static string Affiche(Evenement ev)
    {
        if (!string.IsNullOrWhiteSpace(ev.ImageUrl)) return ev.ImageUrl;
        var nom = ev.Titre == "Conférence : IA et éthique" ? "ethique" : ev.Categorie switch
        {
            CategorieEvenement.Concert => "concert",
            CategorieEvenement.Conference => "conference",
            CategorieEvenement.Festival => "festival",
            CategorieEvenement.Sport => "sport",
            CategorieEvenement.Theatre => "theatre",
            CategorieEvenement.Soiree => "soiree",
            CategorieEvenement.Atelier => "atelier",
            _ => "conference"
        };
        return $"/images/evenements/{nom}.jpg";
    }

    public static string Icone(CategorieEvenement c) => c switch
    {
        CategorieEvenement.Concert => "bi-music-note-beamed",
        CategorieEvenement.Conference => "bi-mic",
        CategorieEvenement.Festival => "bi-stars",
        CategorieEvenement.Sport => "bi-trophy",
        CategorieEvenement.Theatre => "bi-emoji-laughing",
        CategorieEvenement.Soiree => "bi-balloon",
        CategorieEvenement.Atelier => "bi-tools",
        _ => "bi-calendar-event"
    };
}
