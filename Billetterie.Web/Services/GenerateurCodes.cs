using System.Security.Cryptography;

namespace Billetterie.Web.Services;

public static class GenerateurCodes
{
    // Sans 0/O ni 1/I pour éviter les confusions à la saisie manuelle.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    /// <summary>Code aléatoire cryptographiquement sûr (impossible à deviner).</summary>
    public static string Aleatoire(int longueur)
    {
        var bytes = RandomNumberGenerator.GetBytes(longueur);
        var chars = new char[longueur];
        for (int i = 0; i < longueur; i++)
            chars[i] = Alphabet[bytes[i] % Alphabet.Length];
        return new string(chars);
    }

    /// <summary>Code de billet, ex. TK-7QH4-MZ2P-KD9X.</summary>
    public static string CodeBillet()
    {
        var c = Aleatoire(12);
        return $"TK-{c[..4]}-{c[4..8]}-{c[8..]}";
    }

    /// <summary>Référence de commande, ex. CMD-20261207-8F3K2Q.</summary>
    public static string ReferenceCommande(DateTime date) => $"CMD-{date:yyyyMMdd}-{Aleatoire(6)}";
}
