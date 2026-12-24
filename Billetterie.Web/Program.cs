using System.Globalization;
using Billetterie.Web.Data;
using Billetterie.Web.Models;
using Billetterie.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de données MySQL (XAMPP) ----------
// Résolution différée pour permettre la configuration par environnement et par les tests.
builder.Services.AddDbContext<ApplicationDbContext>((services, options) =>
{
    var connexion = services.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Chaîne de connexion 'DefaultConnection' introuvable.");
    var version = services.GetRequiredService<IConfiguration>()["Database:ServerVersion"] ?? "10.4.0-mariadb";
    options.UseMySql(connexion, ServerVersion.Parse(version));
});

// ---------- Comptes et rôles (ASP.NET Core Identity) ----------
builder.Services
    .AddIdentity<Utilisateur, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<IdentityErreursFr>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Connexion";
    options.LogoutPath = "/Account/Deconnexion";
    options.AccessDeniedPath = "/Account/AccesRefuse";
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
});

// ---------- Services de l'application ----------
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community; // gratuit pour un projet étudiant
builder.Services.AddSingleton<IQrCodeService, QrCodeService>();
builder.Services.AddSingleton<IBilletPdfService, BilletPdfService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ICommandeService, CommandeService>();

builder.Services.AddControllersWithViews(options =>
{
    // Messages de validation par défaut en français
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    m.SetMissingBindRequiredValueAccessor(_ => "Ce champ est obligatoire.");
    m.SetAttemptedValueIsInvalidAccessor((valeur, _) => $"La valeur « {valeur} » est invalide.");
    m.SetValueIsInvalidAccessor(valeur => $"La valeur « {valeur} » est invalide.");
    m.SetValueMustBeANumberAccessor(_ => "Ce champ doit être un nombre.");
});

var app = builder.Build();

// Création de la base + données de démonstration
using (var scope = app.Services.CreateScope())
{
    await DbSeeder.InitialiserAsync(scope.ServiceProvider,
        app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("DemoData:Enabled"));
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Culture invariante pour les formulaires (le point « . » comme séparateur décimal),
// l'affichage en français est géré par la classe Format.
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = new[] { CultureInfo.InvariantCulture },
    SupportedUICultures = new[] { CultureInfo.InvariantCulture }
});

// Docker local utilise HTTP sur localhost ; HTTPS reste activé par défaut.
if (app.Configuration.GetValue("HttpsRedirection:Enabled", true))
    app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Point d'entrée accessible aux tests d'intégration ASP.NET Core.
public partial class Program { }
