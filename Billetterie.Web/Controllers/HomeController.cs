using System.Diagnostics;
using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Controllers;

public class HomeController : BaseController
{
    private readonly ApplicationDbContext _db;
    private readonly ICommandeService _commandes;

    public HomeController(ApplicationDbContext db, ICommandeService commandes)
    {
        _db = db;
        _commandes = commandes;
    }

    public async Task<IActionResult> Index()
    {
        var prochains = await _db.Evenements
            .Include(e => e.TypesBillets)
            .Where(e => e.EstPublie && e.DateDebut >= DateTime.Now)
            .OrderBy(e => e.DateDebut)
            .Take(6)
            .ToListAsync();

        ViewBag.NbEvenements = await _db.Evenements.CountAsync(e => e.EstPublie && e.DateDebut >= DateTime.Now);
        ViewBag.NbVilles = await _db.Evenements.Where(e => e.EstPublie && e.DateDebut >= DateTime.Now)
                                               .Select(e => e.Ville).Distinct().CountAsync();
        return View(await EvenementsController.ConstruireCartesAsync(prochains, _commandes));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
