using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Tunnel d'achat : choix des billets → paiement simulé → confirmation.</summary>
[Authorize]
public class AchatController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly ICommandeService _commandes;
    private readonly UserManager<Utilisateur> _userManager;

    public AchatController(ApplicationDbContext db, ICommandeService commandes, UserManager<Utilisateur> userManager)
    {
        _db = db;
        _commandes = commandes;
        _userManager = userManager;
    }

    /// <summary>Étape 1 → 2 : reçoit les quantités choisies sur la page de l'événement.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Panier(int evenementId, Dictionary<int, int> quantites)
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        var vm = new PaiementVM
        {
            EvenementId = evenementId,
            Quantites = quantites.Where(q => q.Value > 0).ToDictionary(q => q.Key, q => q.Value),
            NomParticipant = utilisateur?.NomComplet ?? ""
        };

        if (vm.Quantites.Count == 0)
        {
            Erreur("Choisissez au moins un billet.");
            return RedirectToAction("Details", "Evenements", new { id = evenementId });
        }

        if (!await RemplirAffichageAsync(vm)) return NotFound();
        return View("Paiement", vm);
    }

    /// <summary>Étape 2 → 3 : paiement simulé et création de la commande.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Payer(PaiementVM vm)
    {
        if (!ModelState.IsValid)
        {
            if (!await RemplirAffichageAsync(vm)) return NotFound();
            return View("Paiement", vm);
        }

        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return Challenge();

        var resultat = await _commandes.CreerCommandeAsync(utilisateur, vm.EvenementId, vm.Quantites, vm.NomParticipant, vm.NumeroCarte);
        if (!resultat.Succes)
        {
            Erreur(resultat.Erreur!);
            return RedirectToAction("Details", "Evenements", new { id = vm.EvenementId });
        }

        return RedirectToAction(nameof(Confirmation), new { id = resultat.Commande!.Id });
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var commande = await _db.Commandes
            .Include(c => c.Billets).ThenInclude(b => b.TypeBillet).ThenInclude(t => t!.Evenement)
            .FirstOrDefaultAsync(c => c.Id == id && c.UtilisateurId == UtilisateurId);
        if (commande == null) return NotFound();

        ViewBag.EmailId = await _db.EmailsSimules
            .Where(m => m.CommandeId == id)
            .Select(m => (int?)m.Id)
            .FirstOrDefaultAsync();
        return View(commande);
    }

    /// <summary>Charge l'événement et calcule les lignes du panier pour l'affichage.</summary>
    private async Task<bool> RemplirAffichageAsync(PaiementVM vm)
    {
        vm.Evenement = await _db.Evenements.Include(e => e.TypesBillets)
            .FirstOrDefaultAsync(e => e.Id == vm.EvenementId && e.EstPublie);
        if (vm.Evenement == null || vm.Evenement.EstPasse) return false;
        if (vm.Quantites.Any(q => q.Value < 0 ||
            (q.Value > 0 && !vm.Evenement.TypesBillets.Any(t => t.Id == q.Key && q.Value <= t.MaxParCommande))))
            return false;

        vm.Lignes = vm.Evenement.TypesBillets
            .Where(t => vm.Quantites.ContainsKey(t.Id) && vm.Quantites[t.Id] > 0)
            .Select(t => new LignePanierVM
            {
                TypeBilletId = t.Id,
                Nom = t.Nom,
                Prix = t.Prix,
                Quantite = vm.Quantites[t.Id]
            }).ToList();
        return true;
    }
}
