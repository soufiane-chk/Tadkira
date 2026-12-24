using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

/// <summary>Administration : gestion des utilisateurs et de leurs rôles.</summary>
[Authorize(Roles = Roles.Admin)]
public class AdminController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<Utilisateur> _userManager;

    public AdminController(ApplicationDbContext db, UserManager<Utilisateur> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Utilisateurs(string? recherche, string? role)
    {
        var requete = _userManager.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(recherche))
            requete = requete.Where(u => u.NomComplet.Contains(recherche) || u.Email!.Contains(recherche));
        var utilisateurs = await requete.OrderBy(u => u.NomComplet).ToListAsync();

        // Rôle de chaque utilisateur (jointure sur la table AspNetUserRoles)
        var rolesParUtilisateur = await (from ur in _db.UserRoles
                                         join r in _db.Roles on ur.RoleId equals r.Id
                                         select new { ur.UserId, r.Name }).ToListAsync();
        var nbCommandes = await _db.Commandes.GroupBy(c => c.UtilisateurId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
        var nbEvenements = await _db.Evenements.GroupBy(e => e.OrganisateurId)
            .Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);

        var lignes = utilisateurs.Select(u => new LigneUtilisateurVM
        {
            Utilisateur = u,
            Role = rolesParUtilisateur.FirstOrDefault(r => r.UserId == u.Id)?.Name ?? "-",
            NbCommandes = nbCommandes.GetValueOrDefault(u.Id),
            NbEvenements = nbEvenements.GetValueOrDefault(u.Id)
        }).ToList();

        if (!string.IsNullOrWhiteSpace(role)) lignes = lignes.Where(l => l.Role == role).ToList();

        ViewBag.Recherche = recherche;
        ViewBag.Role = role;
        return View(lignes);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangerRole(string id, string role)
    {
        if (!Roles.Tous.Contains(role)) return BadRequest();
        if (id == UtilisateurId)
        {
            Erreur("Vous ne pouvez pas modifier votre propre rôle.");
            return RedirectToAction(nameof(Utilisateurs));
        }

        var utilisateur = await _userManager.FindByIdAsync(id);
        if (utilisateur == null) return NotFound();

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var actuels = await _userManager.GetRolesAsync(utilisateur);
        var retrait = await _userManager.RemoveFromRolesAsync(utilisateur, actuels);
        var ajout = retrait.Succeeded ? await _userManager.AddToRoleAsync(utilisateur, role) : retrait;
        var stamp = ajout.Succeeded ? await _userManager.UpdateSecurityStampAsync(utilisateur) : ajout;
        if (!stamp.Succeeded)
        {
            await transaction.RollbackAsync();
            Erreur("Impossible de modifier le rôle : " + string.Join(" ", stamp.Errors.Select(e => e.Description)));
            return RedirectToAction(nameof(Utilisateurs));
        }
        await transaction.CommitAsync();
        // Identity réévalue le security stamp lors de sa prochaine validation périodique.
        Succes($"{utilisateur.NomComplet} est maintenant « {role} ».");
        return RedirectToAction(nameof(Utilisateurs));
    }
}
