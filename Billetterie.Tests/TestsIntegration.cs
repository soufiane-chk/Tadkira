using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Billetterie.Tests;

public class TestsIntegration : IClassFixture<MariaDbFixture>
{
    private readonly MariaDbFixture _f;
    public TestsIntegration(MariaDbFixture f) => _f = f;

    private async Task<ResultatCommande> Acheter(int ev, int type, int n, string email = MariaDbFixture.Acheteur)
    {
        using var scope = _f.Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<ICommandeService>();
        var client = await db.Users.SingleAsync(u => u.Email == email);
        return await service.CreerCommandeAsync(client, ev, new Dictionary<int, int> { [type] = n }, "Participant test", "4242424242424242");
    }

    [MariaDbFact]
    public async Task Migration_CreeLesTablesEtRolesSansComptesDemo()
    {
        using var scope = _f.Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.NotEmpty(await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal(3, await db.Roles.CountAsync());
        Assert.False(await db.Users.AnyAsync(u => u.Email == "admin@tadkira.ma"));
    }

    [MariaDbFact]
    public async Task Achat_QuotaPrixEmailEtPlacesLiberees()
    {
        var (ev, type) = await _f.CreerEvenementAsync();
        var achat = await Acheter(ev, type, 3);
        Assert.True(achat.Succes, achat.Erreur);
        Assert.Equal(300m, achat.Commande!.MontantTotal);
        Assert.False((await Acheter(ev, type, 2)).Succes);
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var commande = await db.Commandes.Include(c => c.Billets).SingleAsync(c => c.Id == achat.Commande.Id);
            Assert.Equal(3, commande.Billets.Count);
            Assert.Equal(3, commande.Billets.Select(b => b.Code).Distinct().Count());
            Assert.Single(await db.EmailsSimules.Where(e => e.CommandeId == commande.Id).ToListAsync());
            var client = await db.Users.SingleAsync(u => u.Email == MariaDbFixture.Acheteur);
            Assert.Null(await scope.ServiceProvider.GetRequiredService<ICommandeService>().AnnulerCommandeAsync(commande.Id, client));
        }
        Assert.True((await Acheter(ev, type, 3)).Succes);
        using var verification = _f.Scope();
        var vdb = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(StatutCommande.Annulee, (await vdb.Commandes.FindAsync(achat.Commande.Id))!.Statut);
        Assert.Equal(3, await vdb.Billets.CountAsync(b => b.CommandeId == achat.Commande.Id && b.Statut == StatutBillet.Annule));
    }

    [MariaDbFact]
    public async Task Achat_RefuseMaximumEvenementPasseBrouillonEtTypeInvalide()
    {
        var (ev, type) = await _f.CreerEvenementAsync();
        Assert.False((await Acheter(ev, type, 4)).Succes);
        Assert.False((await Acheter(ev, type, 0)).Succes);
        Assert.False((await Acheter(ev, type, -1)).Succes);
        Assert.False((await Acheter(ev, -1, 1)).Succes);
        var (passe, typePasse) = await _f.CreerEvenementAsync(date: DateTime.Now.AddDays(-1));
        Assert.False((await Acheter(passe, typePasse, 1)).Succes);
        var (brouillon, typeBrouillon) = await _f.CreerEvenementAsync(publie: false);
        Assert.False((await Acheter(brouillon, typeBrouillon, 1)).Succes);
    }

    [MariaDbFact]
    public async Task Achat_DeuxAchatsSimultanesNeDepassentPasQuota()
    {
        var (ev, type) = await _f.CreerEvenementAsync(quota: 1);
        var resultats = await Task.WhenAll(Acheter(ev, type, 1), Acheter(ev, type, 1, MariaDbFixture.AutreAcheteur));
        Assert.Single(resultats, r => r.Succes);
        using var scope = _f.Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.Billets.CountAsync(b => b.TypeBilletId == type && b.Statut != StatutBillet.Annule));
    }

    [MariaDbFact]
    public async Task Annulation_RefuseAutreAcheteurEtMoinsDe48Heures()
    {
        var (ev, type) = await _f.CreerEvenementAsync(date: DateTime.Now.AddHours(24));
        var achat = await Acheter(ev, type, 1);
        Assert.True(achat.Succes, achat.Erreur);
        using var scope = _f.Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var svc = scope.ServiceProvider.GetRequiredService<ICommandeService>();
        var autre = await db.Users.SingleAsync(u => u.Email == MariaDbFixture.AutreAcheteur);
        var client = await db.Users.SingleAsync(u => u.Email == MariaDbFixture.Acheteur);
        Assert.NotNull(await svc.AnnulerCommandeAsync(achat.Commande!.Id, autre));
        Assert.Contains("48", await svc.AnnulerCommandeAsync(achat.Commande.Id, client));
    }

    [MariaDbFact]
    public async Task Navigation_AutorisationsEtCatalogue()
    {
        using var anon = _f.NouveauClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/Evenements")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await anon.GetAsync("/MesBillets")).StatusCode);
        var (brouillon, _) = await _f.CreerEvenementAsync(publie: false);
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/Evenements/Details/" + brouillon)).StatusCode);
        using var participant = await Connecter(MariaDbFixture.Acheteur);
        var adminInterdit = await participant.GetAsync("/Admin/Utilisateurs");
        Assert.Equal(HttpStatusCode.Redirect, adminInterdit.StatusCode);
        Assert.Contains("AccesRefuse", adminInterdit.Headers.Location!.ToString());
        using var admin = await Connecter(MariaDbFixture.Admin);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/Admin/Utilisateurs")).StatusCode);
        using var orga = await Connecter(MariaDbFixture.Organisateur);
        Assert.Equal(HttpStatusCode.OK, (await orga.GetAsync("/TableauDeBord")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await orga.GetAsync("/Gestion")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await orga.GetAsync("/Scan")).StatusCode);
        using var autre = await Connecter(MariaDbFixture.AutreOrganisateur);
        Assert.Equal(HttpStatusCode.NotFound, (await autre.GetAsync("/Gestion/Modifier/" + brouillon)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await autre.GetAsync("/Scan?evenementId=" + brouillon)).StatusCode);
    }

    [MariaDbFact]
    public async Task ParcoursHttp_AchatPdfMailScanEtControleAcces()
    {
        var (ev, type) = await _f.CreerEvenementAsync(date: DateTime.Now.AddMinutes(20));
        using var client = await Connecter(MariaDbFixture.Acheteur);
        var page = await client.GetStringAsync("/Evenements/Details/" + ev);
        var panier = await Poster(client, "/Achat/Panier", page, ("evenementId", ev.ToString()), ($"quantites[{type}]", "2"));
        Assert.Equal(HttpStatusCode.OK, panier.StatusCode);
        var paiement = await panier.Content.ReadAsStringAsync();
        var confirmation = await Poster(client, "/Achat/Payer", paiement,
            ("EvenementId", ev.ToString()), ($"Quantites[{type}]", "2"), ("NomParticipant", "Participant test"),
            ("NumeroCarte", "4242 4242 4242 4242"), ("Expiration", "12/29"), ("Cvc", "123"));
        Assert.Equal(HttpStatusCode.Redirect, confirmation.StatusCode);
        Assert.Contains("Confirmation", confirmation.Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(confirmation.Headers.Location)).StatusCode);
        int billetId, commandeId, emailId;
        string code;
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var b = await db.Billets.FirstAsync(b => b.TypeBilletId == type);
            billetId = b.Id; commandeId = b.CommandeId; code = b.Code;
            emailId = await db.EmailsSimules.Where(m => m.CommandeId == commandeId).Select(m => m.Id).SingleAsync();
        }
        var pdf = await client.GetAsync("/MesBillets/PdfCommande/" + commandeId);
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString((await pdf.Content.ReadAsByteArrayAsync())[..5]));
        Assert.Equal("image/png", (await client.GetAsync("/MesBillets/Qr/" + billetId)).Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Emails/Details/" + emailId)).StatusCode);
        using var autreClient = await Connecter(MariaDbFixture.AutreAcheteur);
        Assert.Equal(HttpStatusCode.NotFound, (await autreClient.GetAsync("/MesBillets/Pdf/" + billetId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await autreClient.GetAsync("/Emails/Details/" + emailId)).StatusCode);

        using var orga = await Connecter(MariaDbFixture.Organisateur);
        var scan = await orga.GetStringAsync("/Scan?evenementId=" + ev);
        Assert.Equal("inconnu", await Scanner(orga, scan, "INCONNU", ev));
        Assert.Equal("ok", await Scanner(orga, scan, code, ev));
        Assert.Equal("deja_utilise", await Scanner(orga, scan, code, ev));
        using var autreOrga = await Connecter(MariaDbFixture.AutreOrganisateur);
        // Un jeton valide est nécessaire même si le compte ne possède pas cet événement.
        var autrePage = await autreOrga.GetStringAsync("/Account/Profil");
        Assert.Equal("interdit", await Scanner(autreOrga, autrePage, code, ev));
        using var verification = _f.Scope();
        var vdb = verification.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var acheteur = await vdb.Users.SingleAsync(u => u.Email == MariaDbFixture.Acheteur);
        Assert.Contains("scanné", await verification.ServiceProvider.GetRequiredService<ICommandeService>().AnnulerCommandeAsync(commandeId, acheteur));
        Assert.Equal(StatutBillet.Utilise, (await vdb.Billets.FindAsync(billetId))!.Statut);
    }

    [MariaDbFact]
    public async Task Profil_ModificationPersisteEtCsrfObligatoire()
    {
        using var client = await Connecter(MariaDbFixture.AutreAcheteur);
        var page = await client.GetStringAsync("/Account/Profil");
        var sansToken = await client.PostAsync("/Account/Profil", new FormUrlEncodedContent(new Dictionary<string, string> { ["NomComplet"] = "Injection" }));
        Assert.Equal(HttpStatusCode.BadRequest, sansToken.StatusCode);
        var resultat = await Poster(client, "/Account/Profil", page, ("NomComplet", "Nouveau nom"), ("Telephone", "+212600000000"));
        Assert.Equal(HttpStatusCode.Redirect, resultat.StatusCode);
        using var scope = _f.Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == MariaDbFixture.AutreAcheteur);
        Assert.Equal("Nouveau nom", user.NomComplet);
        Assert.Equal("+212600000000", user.PhoneNumber);
    }

    [MariaDbFact]
    public async Task Gestion_CreationModificationTypeExportEtSuppression()
    {
        using var orga = await Connecter(MariaDbFixture.Organisateur);
        var page = await orga.GetStringAsync("/Gestion/Creer");
        var titre = "CRUD " + Guid.NewGuid().ToString("N");
        var creation = await Poster(orga, "/Gestion/Creer", page, ("Titre", titre), ("Description", "Test CRUD"),
            ("Ville", "Rabat"), ("Lieu", "Salle"), ("DateDebut", DateTime.Now.AddDays(10).ToString("yyyy-MM-ddTHH:mm")),
            ("Categorie", "0"), ("EstPublie", "true"));
        Assert.Equal(HttpStatusCode.Redirect, creation.StatusCode);
        int id;
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            id = await db.Evenements.Where(e => e.Titre == titre).Select(e => e.Id).SingleAsync();
        }
        var modifier = await orga.GetStringAsync("/Gestion/Modifier/" + id);
        var type = await Poster(orga, "/Gestion/EnregistrerType", modifier,
            ("NouveauType.EvenementId", id.ToString()), ("NouveauType.Nom", "VIP"),
            ("NouveauType.Prix", "150"), ("NouveauType.Quota", "20"), ("NouveauType.MaxParCommande", "2"));
        Assert.Equal(HttpStatusCode.Redirect, type.StatusCode);
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Single(await db.TypesBillets.Where(t => t.EvenementId == id && t.Nom == "VIP").ToListAsync());
        }
        var modif = await Poster(orga, "/Gestion/Modifier/" + id, modifier,
            ("Form.Titre", titre + " modifié"), ("Form.Description", "Test modification"),
            ("Form.Ville", "Rabat"), ("Form.Lieu", "Salle"), ("Form.DateDebut", DateTime.Now.AddDays(10).ToString("yyyy-MM-ddTHH:mm")),
            ("Form.Categorie", "0"), ("Form.EstPublie", "false"));
        Assert.Equal(HttpStatusCode.Redirect, modif.StatusCode);
        using var anon = _f.NouveauClient();
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync("/Evenements/Details/" + id)).StatusCode);
        var export = await orga.GetAsync("/Gestion/ExportCsv/" + id);
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("text/csv", export.Content.Headers.ContentType!.MediaType);
        var liste = await orga.GetStringAsync("/Gestion");
        Assert.Equal(HttpStatusCode.Redirect, (await Poster(orga, "/Gestion/Supprimer/" + id, liste)).StatusCode);
        using var verification = _f.Scope();
        Assert.Null(await verification.ServiceProvider.GetRequiredService<ApplicationDbContext>().Evenements.FindAsync(id));
    }

    [MariaDbFact]
    public async Task Scan_RefuseAvantEtApresLaFenetreSansConsommerLeBillet()
    {
        var (ev, type) = await _f.CreerEvenementAsync(date: DateTime.Now.AddHours(2));
        var achat = await Acheter(ev, type, 1);
        Assert.True(achat.Succes, achat.Erreur);
        var code = achat.Commande!.Billets.Single().Code;
        using var orga = await Connecter(MariaDbFixture.Organisateur);
        var page = await orga.GetStringAsync("/Scan?evenementId=" + ev);
        Assert.Equal("trop_tot", await Scanner(orga, page, code, ev));
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var billet = await db.Billets.SingleAsync(b => b.Code == code);
            Assert.Equal(StatutBillet.Valide, billet.Statut);
            var evenement = await db.Evenements.FindAsync(ev);
            evenement!.DateDebut = DateTime.Now.AddHours(-7);
            await db.SaveChangesAsync();
        }
        Assert.Equal("trop_tard", await Scanner(orga, page, code, ev));
        using (var scope = _f.Scope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var billet = await db.Billets.SingleAsync(b => b.Code == code);
            Assert.Equal(StatutBillet.Valide, billet.Statut);
            Assert.Null(billet.DateUtilisation);
        }
    }

    [MariaDbFact]
    public async Task Scan_DeuxScansSimultanesUneSeuleEntree()
    {
        var (ev, type) = await _f.CreerEvenementAsync(date: DateTime.Now.AddMinutes(20));
        var achat = await Acheter(ev, type, 1);
        Assert.True(achat.Succes, achat.Erreur);
        var code = achat.Commande!.Billets.Single().Code;
        using var a = await Connecter(MariaDbFixture.Organisateur);
        using var b = await Connecter(MariaDbFixture.Organisateur);
        var pa = await a.GetStringAsync("/Scan?evenementId=" + ev);
        var pb = await b.GetStringAsync("/Scan?evenementId=" + ev);
        var resultats = await Task.WhenAll(Scanner(a, pa, code, ev), Scanner(b, pb, code, ev));
        Assert.Single(resultats, x => x == "ok");
        Assert.Single(resultats, x => x == "deja_utilise");
    }

    [MariaDbFact]
    public async Task Inscription_EtChangementMotDePasse()
    {
        using var client = _f.NouveauClient();
        var email = "inscription-" + Guid.NewGuid().ToString("N") + "@test.local";
        var inscription = await client.GetStringAsync("/Account/Inscription");
        var creation = await Poster(client, "/Account/Inscription", inscription,
            ("NomComplet", "Nouveau compte"), ("Email", email), ("MotDePasse", MariaDbFixture.MotDePasse),
            ("ConfirmerMotDePasse", MariaDbFixture.MotDePasse));
        Assert.Equal(HttpStatusCode.Redirect, creation.StatusCode);
        var page = await client.GetStringAsync("/Account/MotDePasse");
        const string nouveau = "Nouveau123!";
        var changement = await Poster(client, "/Account/MotDePasse", page, ("Actuel", MariaDbFixture.MotDePasse),
            ("Nouveau", nouveau), ("Confirmation", nouveau));
        Assert.Equal(HttpStatusCode.Redirect, changement.StatusCode);
        using var autreClient = _f.NouveauClient();
        var login = await autreClient.GetStringAsync("/Account/Connexion");
        Assert.Equal(HttpStatusCode.OK, (await Poster(autreClient, "/Account/Connexion", login,
            ("Email", email), ("MotDePasse", MariaDbFixture.MotDePasse))).StatusCode);
        login = await autreClient.GetStringAsync("/Account/Connexion");
        Assert.Equal(HttpStatusCode.Redirect, (await Poster(autreClient, "/Account/Connexion", login,
            ("Email", email), ("MotDePasse", nouveau))).StatusCode);
    }

    [MariaDbFact]
    public async Task Admin_ChangeRoleEtRefuseModificationDeSonPropreCompte()
    {
        string id, adminId;
        using (var scope = _f.Scope())
        {
            var um = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Utilisateur>>();
            var email = "role-" + Guid.NewGuid().ToString("N") + "@test.local";
            var user = new Utilisateur { UserName = email, Email = email, NomComplet = "Test rôle" };
            Assert.True((await um.CreateAsync(user, MariaDbFixture.MotDePasse)).Succeeded);
            Assert.True((await um.AddToRoleAsync(user, Roles.Participant)).Succeeded);
            id = user.Id;
            adminId = (await um.FindByEmailAsync(MariaDbFixture.Admin))!.Id;
        }
        using var admin = await Connecter(MariaDbFixture.Admin);
        var page = await admin.GetStringAsync("/Admin/Utilisateurs");
        Assert.Equal(HttpStatusCode.Redirect, (await Poster(admin, "/Admin/ChangerRole", page,
            ("id", id), ("role", Roles.Organisateur))).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Poster(admin, "/Admin/ChangerRole", page,
            ("id", adminId), ("role", Roles.Participant))).StatusCode);
        using var verification = _f.Scope();
        var manager = verification.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Utilisateur>>();
        Assert.True(await manager.IsInRoleAsync((await manager.FindByIdAsync(id))!, Roles.Organisateur));
        Assert.True(await manager.IsInRoleAsync((await manager.FindByIdAsync(adminId))!, Roles.Admin));
    }

    private async Task<HttpClient> Connecter(string email)
    {
        var client = _f.NouveauClient();
        var page = await client.GetStringAsync("/Account/Connexion");
        var connexion = await Poster(client, "/Account/Connexion", page, ("Email", email), ("MotDePasse", MariaDbFixture.MotDePasse));
        Assert.Equal(HttpStatusCode.Redirect, connexion.StatusCode);
        return client;
    }

    private static async Task<HttpResponseMessage> Poster(HttpClient client, string url, string html, params (string Nom, string Valeur)[] champs)
    {
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(token.Success, "Jeton anti-CSRF absent de la page.");
        var form = champs.ToDictionary(c => c.Nom, c => c.Valeur);
        form["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups[1].Value);
        return await client.PostAsync(url, new FormUrlEncodedContent(form));
    }

    private static async Task<string?> Scanner(HttpClient client, string page, string code, int ev)
    {
        var response = await Poster(client, "/Scan/Valider", page, ("code", code), ("evenementId", ev.ToString()));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("statut").GetString();
    }
}
