using System.Text;
using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>
/// Espace organisateur : création / modification des événements, des types de billets,
/// et liste des participants. L'admin voit et gère tous les événements.
/// </summary>
[Authorize(Roles = Roles.AdminOuOrganisateur)]
public class GestionController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;

    public GestionController(ApplicationDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    /// <summary>Événements que l'utilisateur connecté a le droit de gérer.</summary>
    private IQueryable<Evenement> MesEvenements() =>
        EstAdmin ? _db.Evenements : _db.Evenements.Where(e => e.OrganisateurId == UtilisateurId);

    // ---------------- Liste ----------------

    public async Task<IActionResult> Index()
    {
        var evenements = await MesEvenements()
            .Include(e => e.TypesBillets).Include(e => e.Organisateur)
            .OrderByDescending(e => e.DateDebut)
            .ToListAsync();

        var ids = evenements.Select(e => e.Id).ToList();
        var stats = await _db.Billets
            .Where(b => ids.Contains(b.TypeBillet!.EvenementId) && b.Statut != StatutBillet.Annule)
            .GroupBy(b => b.TypeBillet!.EvenementId)
            .Select(g => new
            {
                EvenementId = g.Key,
                Vendus = g.Count(),
                Recettes = g.Sum(b => b.PrixPaye),
                Scannes = g.Count(b => b.Statut == StatutBillet.Utilise)
            })
            .ToListAsync();

        var lignes = evenements.Select(e =>
        {
            var s = stats.FirstOrDefault(x => x.EvenementId == e.Id);
            return new LigneMesEvenementsVM
            {
                Evenement = e,
                Capacite = e.TypesBillets.Sum(t => t.Quota),
                Vendus = s?.Vendus ?? 0,
                Recettes = s?.Recettes ?? 0,
                Scannes = s?.Scannes ?? 0
            };
        }).ToList();

        return View(lignes);
    }

    // ---------------- Création ----------------

    [HttpGet]
    public IActionResult Creer() => View(new EvenementFormVM
    {
        DateDebut = DateTime.Today.AddDays(14).AddHours(20)
    });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Creer(EvenementFormVM vm)
    {
        await ValiderAfficheAsync(vm);
        if (vm.DateDebut.HasValue && vm.DateDebut.Value < DateTime.Now)
            ModelState.AddModelError(nameof(vm.DateDebut), "La date doit être dans le futur.");
        if (!ModelState.IsValid) return View(vm);

        var ev = new Evenement
        {
            OrganisateurId = UtilisateurId!,
            DateCreation = DateTime.Now
        };
        AppliquerFormulaire(vm, ev);
        if (vm.Affiche != null) ev.ImageUrl = await EnregistrerAfficheAsync(vm.Affiche);

        _db.Evenements.Add(ev);
        try { await _db.SaveChangesAsync(); }
        catch { SupprimerFichier(ev.ImageUrl); throw; }

        Succes("Événement créé. Ajoutez maintenant les types de billets (Standard, VIP...).");
        return RedirectToAction(nameof(Modifier), new { id = ev.Id });
    }

    // ---------------- Modification ----------------

    [HttpGet]
    public async Task<IActionResult> Modifier(int id)
    {
        var ev = await MesEvenements().Include(e => e.TypesBillets).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();
        return View(await ConstruireModifierVMAsync(ev));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Modifier(int id, [Bind(Prefix = "Form")] EvenementFormVM vm)
    {
        var ev = await MesEvenements().Include(e => e.TypesBillets).FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        await ValiderAfficheAsync(vm, "Form.");
        if (!ModelState.IsValid)
        {
            var page = await ConstruireModifierVMAsync(ev);
            vm.Id = id;
            vm.ImageUrlActuelle = ev.ImageUrl;
            page.Form = vm;
            return View(page);
        }

        AppliquerFormulaire(vm, ev);
        var ancienneAffiche = ev.ImageUrl;
        if (vm.SupprimerAffiche || vm.Affiche != null) ev.ImageUrl = null;
        if (vm.Affiche != null) ev.ImageUrl = await EnregistrerAfficheAsync(vm.Affiche);

        try { await _db.SaveChangesAsync(); }
        catch
        {
            if (ev.ImageUrl != ancienneAffiche) SupprimerFichier(ev.ImageUrl);
            throw;
        }
        if (ancienneAffiche != ev.ImageUrl) SupprimerFichier(ancienneAffiche);
        Succes("Modifications enregistrées.");
        return RedirectToAction(nameof(Modifier), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Supprimer(int id)
    {
        var ev = await MesEvenements().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        bool aDesVentes = await _db.Billets.AnyAsync(b => b.TypeBillet!.EvenementId == id);
        if (aDesVentes)
        {
            // On garde l'historique des ventes : l'événement est seulement retiré de la vente.
            ev.EstPublie = false;
            await _db.SaveChangesAsync();
            Erreur("Des billets ont déjà été vendus : l'événement a été dépublié au lieu d'être supprimé.");
            return RedirectToAction(nameof(Index));
        }

        _db.Evenements.Remove(ev);
        await _db.SaveChangesAsync();
        SupprimerFichier(ev.ImageUrl);
        Succes("Événement supprimé.");
        return RedirectToAction(nameof(Index));
    }

    // ---------------- Types de billets ----------------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EnregistrerType([Bind(Prefix = "NouveauType")] TypeBilletFormVM vm)
    {
        var ev = await MesEvenements().FirstOrDefaultAsync(e => e.Id == vm.EvenementId);
        if (ev == null) return NotFound();

        if (!ModelState.IsValid)
        {
            Erreur(string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)));
            return RedirectToAction(nameof(Modifier), new { id = ev.Id });
        }

        TypeBillet? type;
        if (vm.Id.HasValue)
        {
            type = await _db.TypesBillets.FirstOrDefaultAsync(t => t.Id == vm.Id && t.EvenementId == ev.Id);
            if (type == null) return NotFound();

            int vendus = await _db.Billets.CountAsync(b => b.TypeBilletId == type.Id && b.Statut != StatutBillet.Annule);
            if (vm.Quota < vendus)
            {
                Erreur($"Impossible : {vendus} billets « {type.Nom} » sont déjà vendus, le quota ne peut pas être inférieur.");
                return RedirectToAction(nameof(Modifier), new { id = ev.Id });
            }
        }
        else
        {
            type = new TypeBillet { EvenementId = ev.Id };
            _db.TypesBillets.Add(type);
        }

        type.Nom = vm.Nom.Trim();
        type.Description = string.IsNullOrWhiteSpace(vm.Description) ? null : vm.Description.Trim();
        type.Prix = vm.Prix;
        type.Quota = vm.Quota;
        type.MaxParCommande = vm.MaxParCommande;

        await _db.SaveChangesAsync();
        Succes(vm.Id.HasValue ? $"Billet « {type.Nom} » modifié." : $"Billet « {type.Nom} » ajouté.");
        return RedirectToAction(nameof(Modifier), new { id = ev.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SupprimerType(int id)
    {
        var type = await _db.TypesBillets.Include(t => t.Evenement).FirstOrDefaultAsync(t => t.Id == id);
        if (type == null || (!EstAdmin && type.Evenement!.OrganisateurId != UtilisateurId)) return NotFound();

        if (await _db.Billets.AnyAsync(b => b.TypeBilletId == id))
            Erreur($"Des billets « {type.Nom} » ont été vendus : ce type ne peut pas être supprimé (réduisez plutôt son quota).");
        else
        {
            _db.TypesBillets.Remove(type);
            await _db.SaveChangesAsync();
            Succes($"Billet « {type.Nom} » supprimé.");
        }
        return RedirectToAction(nameof(Modifier), new { id = type.EvenementId });
    }

    // ---------------- Participants ----------------

    public async Task<IActionResult> Participants(int id, string? recherche)
    {
        var ev = await MesEvenements().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        var requete = _db.Billets
            .Include(b => b.TypeBillet).Include(b => b.Commande).ThenInclude(c => c!.Utilisateur)
            .Where(b => b.TypeBillet!.EvenementId == id);
        if (!string.IsNullOrWhiteSpace(recherche))
            requete = requete.Where(b => b.NomParticipant.Contains(recherche) || b.Code.Contains(recherche)
                                         || b.Commande!.Reference.Contains(recherche));

        ViewBag.Evenement = ev;
        ViewBag.Recherche = recherche;
        return View(await requete.OrderBy(b => b.NomParticipant).ToListAsync());
    }

    /// <summary>Export CSV (ouvrable dans Excel) de la liste des participants.</summary>
    public async Task<IActionResult> ExportCsv(int id)
    {
        var ev = await MesEvenements().FirstOrDefaultAsync(e => e.Id == id);
        if (ev == null) return NotFound();

        var billets = await _db.Billets
            .Include(b => b.TypeBillet).Include(b => b.Commande).ThenInclude(c => c!.Utilisateur)
            .Where(b => b.TypeBillet!.EvenementId == id)
            .OrderBy(b => b.NomParticipant)
            .ToListAsync();

        var csv = new StringBuilder();
        csv.AppendLine("Code;Participant;Email acheteur;Type;Prix (MAD);Statut;Commande;Date achat;Scanné le");
        foreach (var b in billets)
        {
            csv.AppendLine(string.Join(";",
                b.Code, Csv(b.NomParticipant), Csv(b.Commande!.Utilisateur?.Email), Csv(b.TypeBillet!.Nom),
                b.PrixPaye.ToString("0.00"), b.Statut.NomAffiche(), b.Commande.Reference,
                b.Commande.DateCommande.ToString("dd/MM/yyyy HH:mm"),
                b.DateUtilisation?.ToString("dd/MM/yyyy HH:mm") ?? ""));
        }

        // BOM UTF-8 pour qu'Excel affiche correctement les accents
        var octets = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        return File(octets, "text/csv", $"participants-{ev.Id}.csv");
    }

    // ---------------- Outils privés ----------------

    private static string Csv(string? s)
    {
        s ??= "";
        if (s.TrimStart().StartsWith('=') || s.TrimStart().StartsWith('+') ||
            s.TrimStart().StartsWith('-') || s.TrimStart().StartsWith('@') ||
            s.StartsWith('\t') || s.StartsWith('\r') || s.StartsWith('\n'))
            s = "'" + s;
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    private static void AppliquerFormulaire(EvenementFormVM vm, Evenement ev)
    {
        ev.Titre = vm.Titre.Trim();
        ev.Description = vm.Description.Trim();
        ev.Lieu = vm.Lieu.Trim();
        ev.Ville = vm.Ville.Trim();
        ev.Categorie = vm.Categorie;
        ev.DateDebut = vm.DateDebut!.Value;
        ev.EstPublie = vm.EstPublie;
    }

    private async Task<ModifierEvenementVM> ConstruireModifierVMAsync(Evenement ev)
    {
        var typeIds = ev.TypesBillets.Select(t => t.Id).ToList();
        var vendus = await _db.Billets
            .Where(b => typeIds.Contains(b.TypeBilletId) && b.Statut != StatutBillet.Annule)
            .GroupBy(b => b.TypeBilletId)
            .Select(g => new { g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.N);

        return new ModifierEvenementVM
        {
            Form = new EvenementFormVM
            {
                Id = ev.Id, Titre = ev.Titre, Description = ev.Description, Lieu = ev.Lieu, Ville = ev.Ville,
                Categorie = ev.Categorie, DateDebut = ev.DateDebut, EstPublie = ev.EstPublie, ImageUrlActuelle = ev.ImageUrl
            },
            Types = ev.TypesBillets.OrderBy(t => t.Prix)
                .Select(t => new LigneGestionTypeVM { Type = t, Vendus = vendus.GetValueOrDefault(t.Id) }).ToList(),
            NouveauType = new TypeBilletFormVM { EvenementId = ev.Id }
        };
    }

    private async Task ValiderAfficheAsync(EvenementFormVM vm, string prefixe = "")
    {
        if (vm.Affiche == null) return;
        var extension = Path.GetExtension(vm.Affiche.FileName).ToLowerInvariant();
        var champ = prefixe + nameof(vm.Affiche);
        if (!ValidationAffiche.ExtensionAcceptee(extension))
            ModelState.AddModelError(champ, "Format accepté : JPG, PNG ou WEBP.");
        else if (vm.Affiche.Length <= 0 || vm.Affiche.Length > ValidationAffiche.TailleMax)
            ModelState.AddModelError(champ, "L'image doit être non vide et ne pas dépasser 3 Mo.");
        else
        {
            using var flux = new MemoryStream();
            await vm.Affiche.CopyToAsync(flux);
            if (!ValidationAffiche.EstImageCompatible(flux.ToArray(), extension))
                ModelState.AddModelError(champ, "Le contenu du fichier ne correspond pas à une image JPG, PNG ou WEBP fixe valide.");
        }
    }

    private async Task<string> EnregistrerAfficheAsync(IFormFile fichier)
    {
        var dossier = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(dossier);
        var nom = $"{Guid.NewGuid():N}{Path.GetExtension(fichier.FileName).ToLowerInvariant()}";
        await using var flux = System.IO.File.Create(Path.Combine(dossier, nom));
        await fichier.CopyToAsync(flux);
        return "/uploads/" + nom;
    }

    private void SupprimerFichier(string? url)
    {
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/")) return;
        var chemin = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(url));
        if (System.IO.File.Exists(chemin)) System.IO.File.Delete(chemin);
    }
}
