using System.Security.Claims;
using Billetterie.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Web.Controllers;

public abstract class BaseController : Controller
{
    protected string? UtilisateurId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    protected bool EstAdmin => User.IsInRole(Roles.Admin);

    protected void Succes(string message) => TempData["Succes"] = message;
    protected void Erreur(string message) => TempData["Erreur"] = message;
}
