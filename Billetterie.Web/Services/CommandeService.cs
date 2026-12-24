using System.Data;
using MySqlConnector;
using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Services;

public record ResultatCommande(bool Succes, string? Erreur, Commande? Commande)
{
    public static ResultatCommande Echec(string erreur) => new(false, erreur, null);
}

public interface ICommandeService
{
    /// <summary>Nombre de billets déjà vendus (non annulés) par type de billet.</summary>
    Task<Dictionary<int, int>> PlacesVenduesAsync(IEnumerable<int> typeBilletIds);

    /// <summary>Crée une commande payée (paiement simulé) si les places sont disponibles.</summary>
    Task<ResultatCommande> CreerCommandeAsync(Utilisateur client, int evenementId,
        IDictionary<int, int> quantites, string nomParticipant, string numeroCarte);

    /// <summary>Annule une commande et libère les places. Renvoie un message d'erreur ou null.</summary>
    Task<string?> AnnulerCommandeAsync(int commandeId, Utilisateur client);
}

public class CommandeService : ICommandeService
{
    /// <summary>Délai minimum avant l'événement pour pouvoir annuler.</summary>
    public static readonly TimeSpan DelaiAnnulation = TimeSpan.FromHours(48);

    private readonly ApplicationDbContext _db;
    private readonly IEmailService _email;

    public CommandeService(ApplicationDbContext db, IEmailService email)
    {
        _db = db;
        _email = email;
    }

    public async Task<Dictionary<int, int>> PlacesVenduesAsync(IEnumerable<int> typeBilletIds)
    {
        var ids = typeBilletIds.ToList();
        return await _db.Billets
            .Where(b => ids.Contains(b.TypeBilletId) && b.Statut != StatutBillet.Annule)
            .GroupBy(b => b.TypeBilletId)
            .Select(g => new { g.Key, Nombre = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Nombre);
    }

    public async Task<ResultatCommande> CreerCommandeAsync(Utilisateur client, int evenementId,
        IDictionary<int, int> quantites, string nomParticipant, string numeroCarte)
    {
        if (string.IsNullOrWhiteSpace(nomParticipant) || nomParticipant.Trim().Length > 100)
            return ResultatCommande.Echec("Indiquez un nom de participant valide.");
        if (quantites.Any(q => q.Value < 0))
            return ResultatCommande.Echec("Quantité invalide.");
        var demandes = quantites.Where(q => q.Value > 0).ToDictionary(q => q.Key, q => q.Value);
        if (demandes.Count == 0)
            return ResultatCommande.Echec("Choisissez au moins un billet.");

        var chiffres = new string((numeroCarte ?? "").Where(c => c is >= '0' and <= '9').ToArray());
        if (chiffres.Length != 16)
            return ResultatCommande.Echec("Le numéro de carte (simulé) doit contenir 16 chiffres.");

        // Transaction SERIALIZABLE : deux acheteurs simultanés ne peuvent pas dépasser le quota.
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var evenement = await _db.Evenements
                .Include(e => e.TypesBillets)
                .FirstOrDefaultAsync(e => e.Id == evenementId && e.EstPublie);

            if (evenement == null)
                return ResultatCommande.Echec("Cet événement n'existe pas ou n'est plus en vente.");
            if (evenement.EstPasse)
                return ResultatCommande.Echec("Cet événement est déjà passé.");

            var vendues = await PlacesVenduesAsync(evenement.TypesBillets.Select(t => t.Id));

            var commande = new Commande
            {
                Reference = GenerateurCodes.ReferenceCommande(DateTime.Now),
                DateCommande = DateTime.Now,
                UtilisateurId = client.Id,
                CarteDerniersChiffres = chiffres[^4..],
                Statut = StatutCommande.Payee
            };

            foreach (var (typeId, quantite) in demandes)
            {
                var type = evenement.TypesBillets.FirstOrDefault(t => t.Id == typeId);
                if (type == null)
                    return ResultatCommande.Echec("Type de billet invalide.");
                if (quantite > type.MaxParCommande)
                    return ResultatCommande.Echec($"Maximum {type.MaxParCommande} billets « {type.Nom} » par commande.");

                var restantes = type.Quota - vendues.GetValueOrDefault(type.Id);
                if (quantite > restantes)
                    return ResultatCommande.Echec(restantes <= 0
                        ? $"Les billets « {type.Nom} » sont épuisés."
                        : $"Il ne reste que {restantes} billet(s) « {type.Nom} ».");

                for (int i = 0; i < quantite; i++)
                {
                    commande.Billets.Add(new Billet
                    {
                        Code = GenerateurCodes.CodeBillet(),
                        NomParticipant = nomParticipant.Trim(),
                        PrixPaye = type.Prix,
                        TypeBilletId = type.Id,
                        TypeBillet = type,
                        Statut = StatutBillet.Valide
                    });
                }
            }

            commande.MontantTotal = commande.Billets.Sum(b => b.PrixPaye);
            _db.Commandes.Add(commande);
            _email.ConfirmationCommande(commande, client, evenement);

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return new ResultatCommande(true, null, commande);
        }
        catch (Exception ex) when (EstConflitBase(ex))
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            return ResultatCommande.Echec("Un conflit est survenu (plusieurs achats en même temps). Veuillez réessayer.");
        }
    }

    public async Task<string?> AnnulerCommandeAsync(int commandeId, Utilisateur client)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var commande = await _db.Commandes
                .Include(c => c.Billets).ThenInclude(b => b.TypeBillet).ThenInclude(t => t!.Evenement)
                .FirstOrDefaultAsync(c => c.Id == commandeId && c.UtilisateurId == client.Id);

            if (commande == null) return "Commande introuvable.";
            if (commande.Statut == StatutCommande.Annulee) return "Cette commande est déjà annulée.";

            var evenement = commande.Billets.First().TypeBillet!.Evenement!;
            if (commande.Billets.Any(b => b.Statut == StatutBillet.Utilise))
                return "Impossible d'annuler : un billet de cette commande a déjà été scanné.";
            if (evenement.DateDebut - DateTime.Now < DelaiAnnulation)
                return "L'annulation n'est possible que jusqu'à 48 heures avant l'événement.";

            commande.Statut = StatutCommande.Annulee;
            foreach (var b in commande.Billets) b.Statut = StatutBillet.Annule;

            _email.AnnulationCommande(commande, client, evenement);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
            return null;
        }
        catch (Exception ex) when (EstConflitBase(ex))
        {
            await transaction.RollbackAsync();
            _db.ChangeTracker.Clear();
            return "Une modification concurrente est survenue. Veuillez réessayer.";
        }
    }

    // Pomelo peut envelopper le deadlock MySQL dans DbUpdateException puis InvalidOperationException.
    // Ne pas masquer les erreurs de programmation ou de connexion non liées à un conflit.
    internal static bool EstConflitBase(Exception ex)
    {
        for (Exception? e = ex; e != null; e = e.InnerException)
            if (e is MySqlException { Number: 1205 or 1213 or 1062 })
                return true;
        return false;
    }

}
