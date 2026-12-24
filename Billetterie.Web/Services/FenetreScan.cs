namespace Billetterie.Web.Services;

/// <summary>Plage de contrôle commune à l'interface et au serveur, en heure locale.</summary>
public static class FenetreScan
{
    public static readonly TimeSpan Avant = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan Apres = TimeSpan.FromHours(6);

    public static DateTime Ouverture(DateTime debut) => debut.Subtract(Avant);
    public static DateTime Fermeture(DateTime debut) => debut.Add(Apres);

    public static string? Refus(DateTime debut, DateTime maintenant) =>
        maintenant < Ouverture(debut) ? "trop_tot" :
        maintenant > Fermeture(debut) ? "trop_tard" : null;
}
