using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Espace participant : commandes, billets, QR codes et PDF.</summary>
[Authorize]
public class MesBilletsController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly IQrCodeService _qr;
    private readonly IBilletPdfService _pdf;
    private readonly ICommandeService _commandes;
    private readonly UserManager<Utilisateur> _userManager;

    public MesBilletsController(ApplicationDbContext db, IQrCodeService qr, IBilletPdfService pdf,
        ICommandeService commandes, UserManager<Utilisateur> userManager)
    {
        _db = db;
        _qr = qr;
        _pdf = pdf;
        _commandes = commandes;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var commandes = await _db.Commandes
            .Include(c => c.Billets).ThenInclude(b => b.TypeBillet).ThenInclude(t => t!.Evenement)
            .Where(c => c.UtilisateurId == UtilisateurId)
            .OrderByDescending(c => c.DateCommande)
            .ToListAsync();
        return View(commandes);
    }

    public async Task<IActionResult> Billet(int id)
    {
        var billet = await ChargerBillets().FirstOrDefaultAsync(b => b.Id == id);
        if (billet == null || !PeutVoir(billet)) return NotFound();
        return View(billet);
    }

    /// <summary>Image PNG du QR code d'un billet.</summary>
    public async Task<IActionResult> Qr(int id)
    {
        var billet = await ChargerBillets().FirstOrDefaultAsync(b => b.Id == id);
        if (billet == null || !PeutVoir(billet)) return NotFound();
        return File(_qr.GenererPng(billet.Code), "image/png");
    }

    /// <summary>PDF d'un seul billet.</summary>
    public async Task<IActionResult> Pdf(int id)
    {
        var billet = await ChargerBillets().FirstOrDefaultAsync(b => b.Id == id);
        if (billet == null || !PeutVoir(billet)) return NotFound();
        return File(_pdf.Generer(new[] { billet }), "application/pdf", $"billet-{billet.Code}.pdf");
    }

    /// <summary>PDF de tous les billets d'une commande.</summary>
    public async Task<IActionResult> PdfCommande(int id)
    {
        var billets = await ChargerBillets().Where(b => b.CommandeId == id).ToListAsync();
        if (billets.Count == 0 || !billets.All(PeutVoir)) return NotFound();
        return File(_pdf.Generer(billets), "application/pdf", $"billets-{billets[0].Commande!.Reference}.pdf");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Annuler(int id)
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return Challenge();

        var erreur = await _commandes.AnnulerCommandeAsync(id, utilisateur);
        if (erreur != null) Erreur(erreur);
        else Succes("Commande annulée. Un email de confirmation vous a été envoyé.");
        return RedirectToAction(nameof(Index));
    }

    private IQueryable<Billet> ChargerBillets() => _db.Billets
        .Include(b => b.Commande)
        .Include(b => b.TypeBillet).ThenInclude(t => t!.Evenement);

    /// <summary>Le propriétaire, l'organisateur de l'événement ou l'admin peuvent voir un billet.</summary>
    private bool PeutVoir(Billet b) =>
        b.Commande!.UtilisateurId == UtilisateurId
        || b.TypeBillet!.Evenement!.OrganisateurId == UtilisateurId
        || EstAdmin;
}
