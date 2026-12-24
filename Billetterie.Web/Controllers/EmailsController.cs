using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Billetterie.Web.Controllers;

/// <summary>Boîte mail simulée : affiche les emails « envoyés » par l'application.</summary>
[Authorize]
public class EmailsController : BaseController
{
    private readonly ApplicationDbContext _db;

    public EmailsController(ApplicationDbContext db) => _db = db;

    private string? EmailConnecte => User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;

    public async Task<IActionResult> Index(bool tous = false)
    {
        var email = EmailConnecte;
        var requete = _db.EmailsSimules.AsQueryable();
        if (!(tous && EstAdmin)) requete = requete.Where(m => m.Destinataire == email);

        ViewBag.Tous = tous && EstAdmin;
        return View(await requete.OrderByDescending(m => m.DateEnvoi).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var mail = await _db.EmailsSimules
            .Include(m => m.Commande).ThenInclude(c => c!.Billets)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (mail == null || (mail.Destinataire != EmailConnecte && !EstAdmin)) return NotFound();

        if (!mail.EstLu && mail.Destinataire == EmailConnecte)
        {
            mail.EstLu = true;
            await _db.SaveChangesAsync();
        }
        return View(mail);
    }
}
