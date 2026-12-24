using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Contrôle des billets à l'entrée (scan du QR code avec la caméra ou saisie du code).</summary>
[Authorize(Roles = Roles.AdminOuOrganisateur)]
public class ScanController : BaseController
{
    private readonly ApplicationDbContext _db;

    public ScanController(ApplicationDbContext db) => _db = db;

    private IQueryable<Evenement> MesEvenements() =>
        EstAdmin ? _db.Evenements : _db.Evenements.Where(e => e.OrganisateurId == UtilisateurId);

    public async Task<IActionResult> Index(int? evenementId)
    {
        var evenements = await MesEvenements()
            .Where(e => e.DateDebut >= DateTime.Today.AddDays(-2))   // événements récents ou à venir
            .OrderBy(e => e.DateDebut)
            .ToListAsync();

        if (evenementId.HasValue && evenements.All(e => e.Id != evenementId.Value))
            return NotFound();
        evenementId ??= evenements.FirstOrDefault()?.Id;
        var vm = new ScanVM { EvenementId = evenementId, Evenements = evenements };
        if (evenementId.HasValue)
        {
            vm.Vendus = await _db.Billets.CountAsync(b => b.TypeBillet!.EvenementId == evenementId && b.Statut != StatutBillet.Annule);
            vm.Scannes = await _db.Billets.CountAsync(b => b.TypeBillet!.EvenementId == evenementId && b.Statut == StatutBillet.Utilise);
        }
        return View(vm);
    }

    /// <summary>Valide un billet. Appelé en AJAX par la page de scan ; renvoie du JSON.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Valider(string code, int evenementId)
    {
        code = (code ?? "").Trim().ToUpperInvariant();
        var billet = await _db.Billets
            .Include(b => b.TypeBillet).ThenInclude(t => t!.Evenement)
            .FirstOrDefaultAsync(b => b.Code == code);

        if (billet == null)
            return Json(new ResultatScanDto { Statut = "inconnu", Message = "Billet inconnu", Code = code, Detail = "Ce code ne correspond à aucun billet." });

        var ev = billet.TypeBillet!.Evenement!;
        var dto = new ResultatScanDto
        {
            Code = billet.Code,
            Participant = billet.NomParticipant,
            TypeBillet = billet.TypeBillet.Nom,
            Evenement = ev.Titre
        };

        if (!EstAdmin && ev.OrganisateurId != UtilisateurId)
        {
            dto.Statut = "interdit";
            dto.Message = "Billet d'un autre organisateur";
            return Json(new ResultatScanDto { Statut = "interdit", Message = "Billet inaccessible." });
        }
        if (ev.Id != evenementId)
        {
            dto.Statut = "autre_evenement";
            dto.Message = "Mauvais événement";
            dto.Detail = $"Ce billet est pour « {ev.Titre} » ({Format.DateCourte(ev.DateDebut)}).";
            return Json(dto);
        }
        if (billet.Statut == StatutBillet.Annule)
        {
            dto.Statut = "annule";
            dto.Message = "Billet annulé";
            dto.Detail = "La commande a été annulée et remboursée.";
            return Json(dto);
        }

        // La plage est vérifiée sur le serveur, y compris pour un appel HTTP manuel.
        // Le statut d'un billet déjà utilisé reste consultable pour l'agent autorisé.
        var maintenant = DateTime.Now;
        if (billet.Statut == StatutBillet.Valide && FenetreScan.Refus(ev.DateDebut, maintenant) is string refus)
        {
            dto.Statut = refus;
            dto.Message = refus == "trop_tot" ? "Contrôle pas encore ouvert" : "Contrôle fermé";
            dto.Detail = $"Contrôle autorisé du {Format.DateCourte(FenetreScan.Ouverture(ev.DateDebut))} au {Format.DateCourte(FenetreScan.Fermeture(ev.DateDebut))}.";
            return Json(dto);
        }

        // Mise à jour atomique : si deux agents scannent le même billet en même temps,
        // un seul UPDATE réussit (condition Statut = Valide).
        var nomAgent = User.Identity?.Name ?? "?";
        int lignes = await _db.Billets
            .Where(b => b.Id == billet.Id && b.Statut == StatutBillet.Valide)
            .ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Statut, StatutBillet.Utilise)
                .SetProperty(b => b.DateUtilisation, maintenant)
                .SetProperty(b => b.ScannePar, nomAgent));

        if (lignes == 0)
        {
            await _db.Entry(billet).ReloadAsync();
            if (billet.Statut == StatutBillet.Annule)
                return Json(new ResultatScanDto { Statut = "annule", Message = "Billet annulé" });
            dto.Statut = "deja_utilise";
            dto.Message = "Déjà scanné !";
            dto.Detail = billet.DateUtilisation.HasValue
                ? $"Entrée enregistrée le {Format.DateCourte(billet.DateUtilisation.Value)} par {billet.ScannePar}."
                : "Ce billet a déjà été utilisé.";
        }
        else
        {
            dto.Statut = "ok";
            dto.Message = "Entrée autorisée";
            dto.Detail = $"Billet {billet.TypeBillet.Nom}";
        }

        dto.Scannes = await _db.Billets.CountAsync(b => b.TypeBillet!.EvenementId == evenementId && b.Statut == StatutBillet.Utilise);
        return Json(dto);
    }
}
