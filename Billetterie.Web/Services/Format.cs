using System.Globalization;

namespace Billetterie.Web.Services;

/// <summary>
/// Mise en forme française des dates et des montants pour l'affichage.
/// (Les formulaires utilisent la culture invariante : le point comme séparateur décimal.)
/// </summary>
public static class Format
{
    public static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public static string Prix(decimal montant) =>
        montant == 0 ? "Gratuit" : montant.ToString("#,##0.##", Fr) + " MAD";

    public static string Montant(decimal montant) => montant.ToString("#,##0.00", Fr) + " MAD";

    public static string DateLongue(DateTime d) =>
        Majuscule(d.ToString("dddd d MMMM yyyy", Fr)) + " à " + d.ToString("HH'h'mm", Fr);

    public static string DateCourte(DateTime d) => d.ToString("dd/MM/yyyy HH:mm", Fr);

    public static string Jour(DateTime d) => d.ToString("dd", Fr);

    public static string MoisCourt(DateTime d) => d.ToString("MMM", Fr).TrimEnd('.').ToUpper(Fr);

    private static string Majuscule(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], Fr) + s[1..];
}
