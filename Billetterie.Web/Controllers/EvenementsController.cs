using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Catalogue public des événements.</summary>
public class EvenementsController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly ICommandeService _commandes;

    public EvenementsController(ApplicationDbContext db, ICommandeService commandes)
    {
        _db = db;
        _commandes = commandes;
    }

    public async Task<IActionResult> Index(string? recherche, string? ville, CategorieEvenement? categorie, bool passes = false)
    {
        var requete = _db.Evenements.Include(e => e.TypesBillets).Where(e => e.EstPublie);

        if (!passes) requete = requete.Where(e => e.DateDebut >= DateTime.Now);
        if (!string.IsNullOrWhiteSpace(recherche))
        {
            var r = recherche.Trim();
            requete = requete.Where(e => e.Titre.Contains(r) || e.Description.Contains(r) || e.Lieu.Contains(r));
        }
        if (!string.IsNullOrWhiteSpace(ville)) requete = requete.Where(e => e.Ville == ville);
        if (categorie.HasValue) requete = requete.Where(e => e.Categorie == categorie.Value);

        var evenements = await requete.OrderBy(e => e.DateDebut).ToListAsync();

        var vm = new CatalogueVM
        {
            Evenements = await ConstruireCartesAsync(evenements, _commandes),
            Recherche = recherche,
            Ville = ville,
            Categorie = categorie,
            InclurePasses = passes,
            Villes = await _db.Evenements.Where(e => e.EstPublie).Select(e => e.Ville).Distinct().OrderBy(v => v).ToListAsync()
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var ev = await _db.Evenements
            .Include(e => e.TypesBillets)
            .Include(e => e.Organisateur)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev == null) return NotFound();

        bool peutGerer = EstAdmin || ev.OrganisateurId == UtilisateurId;
        if (!ev.EstPublie && !peutGerer) return NotFound();

        var vendues = await _commandes.PlacesVenduesAsync(ev.TypesBillets.Select(t => t.Id));
        var vm = new DetailsEvenementVM
        {
            Evenement = ev,
            PeutGerer = peutGerer,
            Types = ev.TypesBillets.OrderBy(t => t.Prix).Select(t => new TypeBilletDispoVM
            {
                Type = t,
                Restantes = Math.Max(0, t.Quota - vendues.GetValueOrDefault(t.Id))
            }).ToList()
        };
        return View(vm);
    }

    /// <summary>Calcule prix minimum et places restantes pour une liste d'événements.</summary>
    internal static async Task<List<EvenementCarteVM>> ConstruireCartesAsync(List<Evenement> evenements, ICommandeService commandes)
    {
        var vendues = await commandes.PlacesVenduesAsync(evenements.SelectMany(e => e.TypesBillets).Select(t => t.Id));
        return evenements.Select(e => new EvenementCarteVM
        {
            Evenement = e,
            PrixMin = e.TypesBillets.Count == 0 ? null : e.TypesBillets.Min(t => t.Prix),
            PlacesTotales = e.TypesBillets.Sum(t => t.Quota),
            PlacesRestantes = e.TypesBillets.Sum(t => Math.Max(0, t.Quota - vendues.GetValueOrDefault(t.Id)))
        }).ToList();
    }
}
