using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;

namespace Billetterie.Tests;

// Le serveur doit être fourni explicitement. Le nom de base fourni est ignoré :
// les tests créent et suppriment exclusivement une base tadkira_test_<GUID>.
public sealed class MariaDbFactAttribute : FactAttribute
{
    public MariaDbFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TADKIRA_TEST_CONNECTION")))
            Skip = "Définissez TADKIRA_TEST_CONNECTION pour exécuter les tests MariaDB/MySQL.";
    }
}

public sealed class MariaDbFixture : IAsyncLifetime
{
    public const string MotDePasse = "Integration123!";
    public const string Acheteur = "participant@test.local";
    public const string AutreAcheteur = "autre@test.local";
    public const string Organisateur = "organisateur@test.local";
    public const string AutreOrganisateur = "autreorga@test.local";
    public const string Admin = "admin@test.local";

    private WebApplicationFactory<Program>? _factory;
    public WebApplicationFactory<Program> Factory => _factory ?? throw new InvalidOperationException("Fixture non initialisée.");

    public async Task InitializeAsync()
    {
        var connexion = Environment.GetEnvironmentVariable("TADKIRA_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connexion)) return;
        var chaine = new MySqlConnectionStringBuilder(connexion)
        {
            Database = "tadkira_test_" + Guid.NewGuid().ToString("N"),
            Pooling = false
        };
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = chaine.ConnectionString,
                ["Database:ServerVersion"] = Environment.GetEnvironmentVariable("TADKIRA_TEST_SERVER_VERSION") ?? "10.4.0-mariadb",
                ["DemoData:Enabled"] = "false"
            }));
        });
        using var scope = Factory.Services.CreateScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
        foreach (var (email, role) in new[]
        {
            (Acheteur, Roles.Participant), (AutreAcheteur, Roles.Participant),
            (Organisateur, Roles.Organisateur), (AutreOrganisateur, Roles.Organisateur), (Admin, Roles.Admin)
        })
        {
            var utilisateur = new Utilisateur { NomComplet = email.Split('@')[0], Email = email, UserName = email };
            var creation = await manager.CreateAsync(utilisateur, MotDePasse);
            Assert.True(creation.Succeeded, string.Join(", ", creation.Errors.Select(e => e.Description)));
            var attribution = await manager.AddToRoleAsync(utilisateur, role);
            Assert.True(attribution.Succeeded);
        }
    }

    public async Task DisposeAsync()
    {
        if (_factory == null) return;
        try
        {
            using var scope = Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.StartsWith("tadkira_test_", db.Database.GetDbConnection().Database);
            await db.Database.EnsureDeletedAsync();
        }
        finally { await _factory.DisposeAsync(); }
    }

    public HttpClient NouveauClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    public IServiceScope Scope() => Factory.Services.CreateScope();

    public async Task<(int Evenement, int Type)> CreerEvenementAsync(int quota = 4, int max = 3,
        DateTime? date = null, bool publie = true)
    {
        using var scope = Scope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var organisateur = await db.Users.SingleAsync(u => u.Email == Organisateur);
        var ev = new Evenement
        {
            OrganisateurId = organisateur.Id, Titre = "Test " + Guid.NewGuid().ToString("N"),
            Ville = "Rabat", Lieu = "Salle de test", Description = "Événement de test automatisé",
            Categorie = CategorieEvenement.Concert, DateDebut = date ?? DateTime.Now.AddDays(7), EstPublie = publie
        };
        var type = new TypeBillet { Nom = "Standard", Prix = 100m, Quota = quota, MaxParCommande = max };
        ev.TypesBillets.Add(type);
        db.Evenements.Add(ev);
        await db.SaveChangesAsync();
        return (ev.Id, type.Id);
    }
}
