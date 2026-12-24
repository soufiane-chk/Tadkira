using Billetterie.Web.Models;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Data;

/// <summary>
/// Crée la base si elle n'existe pas, puis insère des données de démonstration :
/// rôles, comptes de test, événements, types de billets et ventes.
/// </summary>
public static class DbSeeder
{
    public static async Task InitialiserAsync(IServiceProvider services, bool donneesDemo)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<Utilisateur>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Une base héritée d'EnsureCreated n'a pas d'historique de migrations.
        // Ne jamais essayer de recréer ses tables ni de supprimer les données existantes.
        if (await db.Database.CanConnectAsync() && !(await db.Database.GetAppliedMigrationsAsync()).Any())
        {
            var tables = await db.Database.SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name <> '__EFMigrationsHistory'")
                .SingleAsync();
            if (tables > 0)
                throw new InvalidOperationException(
                    "Base existante sans historique EF Core. Sauvegardez-la et utilisez une nouvelle base vide (voir README.md). Aucune table n'a été supprimée.");
        }
        await db.Database.MigrateAsync();

        foreach (var role in Roles.Tous)
            if (!await roleManager.RoleExistsAsync(role))
            {
                var resultat = await roleManager.CreateAsync(new IdentityRole(role));
                if (!resultat.Succeeded)
                    throw new InvalidOperationException(string.Join(" ", resultat.Errors.Select(e => e.Description)));
            }

        if (!donneesDemo) return;

        var motDePasseDemo = services.GetRequiredService<IConfiguration>()["DemoData:Password"];
        if (string.IsNullOrWhiteSpace(motDePasseDemo))
            throw new InvalidOperationException("Définissez DemoData:Password avant d'activer les comptes de démonstration.");

        var admin = await CreerUtilisateurAsync(userManager, "admin@tadkira.ma", "Administrateur Tadkira", Roles.Admin, motDePasseDemo);
        var orga1 = await CreerUtilisateurAsync(userManager, "organisateur@tadkira.ma", "Atlas Events", Roles.Organisateur, motDePasseDemo);
        var orga2 = await CreerUtilisateurAsync(userManager, "bde@tadkira.ma", "BDE Ingénieurs", Roles.Organisateur, motDePasseDemo);
        var clients = new List<Utilisateur>
        {
            await CreerUtilisateurAsync(userManager, "participant@tadkira.ma", "Yassine El Amrani", Roles.Participant, motDePasseDemo),
            await CreerUtilisateurAsync(userManager, "salma@tadkira.ma", "Salma Benali", Roles.Participant, motDePasseDemo),
            await CreerUtilisateurAsync(userManager, "omar@tadkira.ma", "Omar Tazi", Roles.Participant, motDePasseDemo),
            await CreerUtilisateurAsync(userManager, "imane@tadkira.ma", "Imane Idrissi", Roles.Participant, motDePasseDemo),
        };

        if (await db.Evenements.AnyAsync()) return; // Données déjà présentes.

        await using var transaction = await db.Database.BeginTransactionAsync();
        var j = DateTime.Today;
        var evenements = new List<Evenement>
        {
            Ev(orga1, "Soirée Gnaoua sous les étoiles", CategorieEvenement.Concert, "Essaouira", "Place Moulay Hassan",
               j.AddDays(18).AddHours(21),
               "Une nuit de musique gnaoua en plein air avec des maâlems venus de tout le Maroc, suivie d'une fusion jazz-gnaoua. Ouverture des portes à 20h.",
               ("Standard", 150m, 300, "Accès à la place, debout"), ("VIP", 450m, 40, "Espace assis face à la scène + boisson"), ("Étudiant", 80m, 100, "Sur présentation de la carte étudiant")),
            Ev(orga1, "Casa Dev Days 2027", CategorieEvenement.Conference, "Casablanca", "Technopark, salle Atlas",
               j.AddDays(35).AddHours(9),
               "Une journée de conférences sur .NET, le cloud et l'IA générative, avec des développeurs marocains et internationaux. Déjeuner et networking inclus.",
               ("Standard", 250m, 200, "Accès à toutes les conférences"), ("VIP", 600m, 30, "Accès + atelier privé + dîner des speakers"), ("Étudiant", 0m, 80, "Gratuit pour les étudiants")),
            Ev(orga2, "Tournoi inter-écoles de futsal", CategorieEvenement.Sport, "Rabat", "Salle omnisports Moulay Abdellah",
               j.AddDays(9).AddHours(14),
               "Seize écoles d'ingénieurs s'affrontent dans un tournoi de futsal. Ambiance garantie, buvette sur place.",
               ("Tribune", 30m, 400, "Placement libre en tribune")),
            Ev(orga1, "Festival du court-métrage étudiant", CategorieEvenement.Festival, "Marrakech", "Cinéma Le Colisée",
               j.AddDays(52).AddHours(18),
               "Trois soirées de projection de courts-métrages réalisés par des étudiants, avec un jury de professionnels et un prix du public.",
               ("Pass 1 soir", 60m, 250, null), ("Pass 3 soirs", 150m, 120, "Accès aux trois soirées")),
            Ev(orga2, "Atelier : ton premier jeu vidéo en C#", CategorieEvenement.Atelier, "Casablanca", "Campus Maarif, salle B12",
               j.AddDays(5).AddHours(10),
               "Atelier pratique de 4 heures : on crée un petit jeu 2D en C# de A à Z. Apportez votre ordinateur portable.",
               ("Participant", 50m, 25, "Places limitées")),
            Ev(orga1, "Hamid au pays des merveilles", CategorieEvenement.Theatre, "Rabat", "Théâtre national",
               j.AddDays(26).AddHours(20).AddMinutes(30),
               "Une comédie en darija qui suit Hamid, un fonctionnaire qui se réveille un matin dans un Maroc où tout fonctionne parfaitement.",
               ("Orchestre", 200m, 150, null), ("Balcon", 120m, 180, null)),
            Ev(orga2, "Soirée d'intégration des ingénieurs", CategorieEvenement.Soiree, "Casablanca", "Rooftop Ain Diab",
               j.AddDays(14).AddHours(21),
               "La soirée de l'année pour souhaiter la bienvenue aux nouvelles promotions : DJ, jeux et surprises.",
               ("Standard", 100m, 200, null), ("VIP", 250m, 20, "Table réservée")),
            Ev(orga1, "Conférence : IA et éthique", CategorieEvenement.Conference, "Casablanca", "Amphithéâtre Ibn Khaldoun",
               j.AddDays(-12).AddHours(15),
               "Table ronde sur les enjeux éthiques de l'intelligence artificielle : biais, vie privée et emploi.",
               ("Standard", 40m, 120, null), ("Étudiant", 0m, 80, null)),
        };
        db.Evenements.AddRange(evenements);
        await db.SaveChangesAsync();

        // Ventes simulées sur les 30 derniers jours, pour alimenter le tableau de bord.
        var aleatoire = new Random(2027);
        foreach (var ev in evenements)
        {
            foreach (var type in ev.TypesBillets)
            {
                int cible = (int)(type.Quota * (0.25 + aleatoire.NextDouble() * 0.6));
                if (type.Nom == "VIP") cible = type.Quota - aleatoire.Next(1, 4); // presque complet
                int vendus = 0;
                while (vendus < cible)
                {
                    var client = clients[aleatoire.Next(clients.Count)];
                    int quantite = Math.Min(aleatoire.Next(1, 5), cible - vendus);
                    var dateLimite = ev.EstPasse ? ev.DateDebut.AddDays(-1) : DateTime.Now;
                    var date = dateLimite.AddDays(-aleatoire.Next(0, 30)).AddMinutes(-aleatoire.Next(0, 1440));

                    var commande = new Commande
                    {
                        Reference = GenerateurCodes.ReferenceCommande(date),
                        DateCommande = date,
                        UtilisateurId = client.Id,
                        CarteDerniersChiffres = aleatoire.Next(1000, 9999).ToString(),
                    };
                    for (int i = 0; i < quantite; i++)
                    {
                        bool utilise = ev.EstPasse && aleatoire.NextDouble() < 0.82;
                        commande.Billets.Add(new Billet
                        {
                            Code = GenerateurCodes.CodeBillet(),
                            NomParticipant = client.NomComplet,
                            PrixPaye = type.Prix,
                            TypeBilletId = type.Id,
                            Statut = utilise ? StatutBillet.Utilise : StatutBillet.Valide,
                            DateUtilisation = utilise ? ev.DateDebut.AddMinutes(-aleatoire.Next(0, 60)) : null,
                            ScannePar = utilise ? "Atlas Events" : null
                        });
                    }
                    commande.MontantTotal = commande.Billets.Sum(b => b.PrixPaye);
                    db.Commandes.Add(commande);
                    vendus += quantite;
                }
            }
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<Utilisateur> CreerUtilisateurAsync(UserManager<Utilisateur> um,
        string email, string nom, string role, string motDePasseDemo)
    {
        var u = await um.FindByEmailAsync(email);
        if (u != null) return u;

        u = new Utilisateur { UserName = email, Email = email, NomComplet = nom, EmailConfirmed = true };
        var resultat = await um.CreateAsync(u, motDePasseDemo);
        if (!resultat.Succeeded)
            throw new InvalidOperationException(string.Join(" ", resultat.Errors.Select(e => e.Description)));
        var attribution = await um.AddToRoleAsync(u, role);
        if (!attribution.Succeeded)
            throw new InvalidOperationException(string.Join(" ", attribution.Errors.Select(e => e.Description)));
        return u;
    }

    private static Evenement Ev(Utilisateur orga, string titre, CategorieEvenement cat, string ville, string lieu,
        DateTime date, string description, params (string Nom, decimal Prix, int Quota, string? Desc)[] types)
    {
        var ev = new Evenement
        {
            Titre = titre, Categorie = cat, Ville = ville, Lieu = lieu, DateDebut = date,
            Description = description, OrganisateurId = orga.Id, EstPublie = true,
            DateCreation = DateTime.Now.AddDays(-40)
        };
        foreach (var t in types)
            ev.TypesBillets.Add(new TypeBillet { Nom = t.Nom, Prix = t.Prix, Quota = t.Quota, Description = t.Desc });
        return ev;
    }
}
