using System.ComponentModel.DataAnnotations;

namespace Billetterie.Web.Models;

public enum CategorieEvenement
{
    Concert,
    [Display(Name = "Conférence")] Conference,
    Festival,
    Sport,
    [Display(Name = "Théâtre")] Theatre,
    [Display(Name = "Soirée")] Soiree,
    Atelier
}

public enum StatutCommande
{
    [Display(Name = "Payée")] Payee,
    [Display(Name = "Annulée")] Annulee
}

public enum StatutBillet
{
    Valide,
    [Display(Name = "Utilisé")] Utilise,
    [Display(Name = "Annulé")] Annule
}

public static class EnumExtensions
{
    /// <summary>Renvoie le nom d'affichage ([Display(Name=...)]) d'une valeur d'énumération.</summary>
    public static string NomAffiche(this Enum valeur)
    {
        var membre = valeur.GetType().GetMember(valeur.ToString()).FirstOrDefault();
        var attribut = membre?.GetCustomAttributes(typeof(DisplayAttribute), false)
                              .OfType<DisplayAttribute>().FirstOrDefault();
        return attribut?.GetName() ?? valeur.ToString();
    }
}

public static class Roles
{
    public const string Admin = "Admin";
    public const string Organisateur = "Organisateur";
    public const string Participant = "Participant";
    public const string AdminOuOrganisateur = Admin + "," + Organisateur;

    public static readonly string[] Tous = { Admin, Organisateur, Participant };
}
