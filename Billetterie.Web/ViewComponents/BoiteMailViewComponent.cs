using System.Security.Claims;
using Billetterie.Web.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.ViewComponents;

/// <summary>Pastille du nombre d'emails non lus dans la barre de navigation.</summary>
public class BoiteMailViewComponent : ViewComponent
{
    private readonly ApplicationDbContext _db;

    public BoiteMailViewComponent(ApplicationDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var principal = HttpContext.User;
        var email = principal.FindFirstValue(ClaimTypes.Email) ?? principal.Identity?.Name;
        int nonLus = email == null ? 0 : await _db.EmailsSimules.CountAsync(m => m.Destinataire == email && !m.EstLu);
        return View(nonLus);
    }
}
