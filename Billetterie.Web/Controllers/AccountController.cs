using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Web.Controllers;

public class AccountController : BaseController
{
    private readonly UserManager<Utilisateur> _userManager;
    private readonly SignInManager<Utilisateur> _signInManager;

    public AccountController(UserManager<Utilisateur> userManager, SignInManager<Utilisateur> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Connexion(string? returnUrl = null) => View(new ConnexionVM { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Connexion(ConnexionVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var resultat = await _signInManager.PasswordSignInAsync(vm.Email, vm.MotDePasse, vm.SeSouvenir, lockoutOnFailure: true);
        if (!resultat.Succeeded)
        {
            ModelState.AddModelError(string.Empty, resultat.IsLockedOut
                ? "Compte temporairement bloqué. Réessayez dans quelques minutes."
                : "Email ou mot de passe incorrect.");
            return View(vm);
        }

        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
            return LocalRedirect(vm.ReturnUrl);

        // Redirection selon le rôle
        var utilisateur = await _userManager.FindByEmailAsync(vm.Email);
        if (utilisateur != null && (await _userManager.IsInRoleAsync(utilisateur, Roles.Organisateur)
                                    || await _userManager.IsInRoleAsync(utilisateur, Roles.Admin)))
            return RedirectToAction("Index", "TableauDeBord");

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Inscription(string? returnUrl = null) => View(new InscriptionVM { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Inscription(InscriptionVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var utilisateur = new Utilisateur
        {
            UserName = vm.Email,
            Email = vm.Email,
            NomComplet = vm.NomComplet.Trim(),
            DateInscription = DateTime.Now
        };
        var resultat = await _userManager.CreateAsync(utilisateur, vm.MotDePasse);
        if (!resultat.Succeeded)
        {
            foreach (var e in resultat.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }

        var attribution = await _userManager.AddToRoleAsync(utilisateur, vm.EstOrganisateur ? Roles.Organisateur : Roles.Participant);
        if (!attribution.Succeeded)
        {
            await _userManager.DeleteAsync(utilisateur);
            foreach (var erreur in attribution.Errors) ModelState.AddModelError("", erreur.Description);
            return View(vm);
        }
        await _signInManager.SignInAsync(utilisateur, isPersistent: false);
        Succes($"Bienvenue {utilisateur.NomComplet} ! Votre compte a été créé.");

        if (vm.EstOrganisateur) return RedirectToAction("Index", "Gestion");
        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return LocalRedirect(vm.ReturnUrl);
        return RedirectToAction("Index", "Evenements");
    }

    [Authorize, HttpGet]
    public async Task<IActionResult> Profil()
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return Challenge();
        ViewBag.Email = utilisateur.Email;
        return View(new ProfilVM { NomComplet = utilisateur.NomComplet, Telephone = utilisateur.PhoneNumber });
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profil(ProfilVM vm)
    {
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return Challenge();
        ViewBag.Email = utilisateur.Email;
        if (!ModelState.IsValid) return View(vm);
        utilisateur.NomComplet = vm.NomComplet.Trim();
        // Pas de prétendue vérification du numéro : un changement annule la confirmation.
        var telephone = string.IsNullOrWhiteSpace(vm.Telephone) ? null : vm.Telephone.Trim();
        if (utilisateur.PhoneNumber != telephone)
        {
            utilisateur.PhoneNumber = telephone;
            utilisateur.PhoneNumberConfirmed = false;
        }
        var resultat = await _userManager.UpdateAsync(utilisateur);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors) ModelState.AddModelError("", erreur.Description);
            return View(vm);
        }
        Succes("Votre profil a été mis à jour.");
        return RedirectToAction(nameof(Profil));
    }

    [Authorize, HttpGet]
    public IActionResult MotDePasse() => View(new ChangerMotDePasseVM());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> MotDePasse(ChangerMotDePasseVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var utilisateur = await _userManager.GetUserAsync(User);
        if (utilisateur == null) return Challenge();
        var resultat = await _userManager.ChangePasswordAsync(utilisateur, vm.Actuel, vm.Nouveau);
        if (!resultat.Succeeded)
        {
            foreach (var erreur in resultat.Errors) ModelState.AddModelError("", erreur.Description);
            return View(vm);
        }
        await _signInManager.RefreshSignInAsync(utilisateur);
        Succes("Votre mot de passe a été modifié.");
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize]
    public async Task<IActionResult> Deconnexion()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccesRefuse() => View();
}
