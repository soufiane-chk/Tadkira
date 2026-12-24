using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Statistiques de ventes (tous les événements de l'organisateur, ou un seul).</summary>
[Authorize(Roles = Roles.AdminOuOrganisateur)]
public class TableauDeBordController : BaseController
{
    private const int NbJours = 30;
    private readonly ApplicationDbContext _db;

    public TableauDeBordController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? evenementId)
    {
        var mesEvenements = EstAdmin ? _db.Evenements : _db.Evenements.Where(e => e.OrganisateurId == UtilisateurId);
        var evenements = await mesEvenements.Include(e => e.TypesBillets).OrderBy(e => e.DateDebut).ToListAsync();

        if (evenementId.HasValue && evenements.All(e => e.Id != evenementId)) return NotFound();
        var perimetre = evenementId.HasValue ? evenements.Where(e => e.Id == evenementId).ToList() : evenements;
        var ids = perimetre.Select(e => e.Id).ToList();

        // Une seule requête : on récupère les ventes du périmètre puis on calcule en mémoire.
        var ventes = await _db.Billets
            .Where(b => ids.Contains(b.TypeBillet!.EvenementId))
            .Select(b => new
            {
                b.PrixPaye,
                b.Statut,
                b.CommandeId,
                Date = b.Commande!.DateCommande,
                Type = b.TypeBillet!.Nom,
                EvenementId = b.TypeBillet.EvenementId
            })
            .ToListAsync();

        var valides = ventes.Where(v => v.Statut != StatutBillet.Annule).ToList();

        var vm = new TableauDeBordVM
        {
            EvenementId = evenementId,
            EvenementsDisponibles = evenements,
            Recettes = valides.Sum(v => v.PrixPaye),
            BilletsVendus = valides.Count,
            BilletsScannes = valides.Count(v => v.Statut == StatutBillet.Utilise),
            Capacite = perimetre.SelectMany(e => e.TypesBillets).Sum(t => t.Quota),
            Commandes = valides.Select(v => v.CommandeId).Distinct().Count(),
            CommandesAnnulees = ventes.Where(v => v.Statut == StatutBillet.Annule).Select(v => v.CommandeId).Distinct().Count()
        };

        // Ventes des 30 derniers jours
        var debut = DateTime.Today.AddDays(-(NbJours - 1));
        for (var jour = debut; jour <= DateTime.Today; jour = jour.AddDays(1))
        {
            var duJour = valides.Where(v => v.Date.Date == jour).ToList();
            vm.JoursLabels.Add(jour.ToString("dd/MM"));
            vm.VentesParJour.Add(duJour.Count);
            vm.RecettesParJour.Add(duJour.Sum(v => v.PrixPaye));
        }

        // Répartition par type de billet
        foreach (var g in valides.GroupBy(v => v.Type).OrderByDescending(g => g.Count()))
        {
            vm.TypesLabels.Add(g.Key);
            vm.VentesParType.Add(g.Count());
        }

        // Classement des événements
        vm.Classement = perimetre.Select(e =>
        {
            var v = valides.Where(x => x.EvenementId == e.Id).ToList();
            return new LigneMesEvenementsVM
            {
                Evenement = e,
                Vendus = v.Count,
                Recettes = v.Sum(x => x.PrixPaye),
                Scannes = v.Count(x => x.Statut == StatutBillet.Utilise),
                Capacite = e.TypesBillets.Sum(t => t.Quota)
            };
        }).OrderByDescending(l => l.Recettes).ToList();

        foreach (var l in vm.Classement.Take(8))
        {
            vm.EvenementsLabels.Add(l.Evenement.Titre.Length > 28 ? l.Evenement.Titre[..27] + "…" : l.Evenement.Titre);
            vm.RecettesParEvenement.Add(l.Recettes);
        }

        // Dernières commandes
        var commandeIds = ventes.OrderByDescending(v => v.Date).Select(v => v.CommandeId).Distinct().Take(8).ToList();
        vm.DernieresCommandes = await _db.Commandes
            .Include(c => c.Utilisateur)
            .Include(c => c.Billets).ThenInclude(b => b.TypeBillet).ThenInclude(t => t!.Evenement)
            .Where(c => commandeIds.Contains(c.Id))
            .OrderByDescending(c => c.DateCommande)
            .ToListAsync();

        return View(vm);
    }
}
