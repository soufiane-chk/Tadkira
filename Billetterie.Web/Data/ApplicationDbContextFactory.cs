using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Billetterie.Web.Data;

/// <summary>Permet de générer les migrations sans serveur MySQL en cours d'exécution.</summary>
public sealed class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var chaine = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Server=localhost;Port=3306;Database=billetterie_db;User=root;Password=;";
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseMySql(chaine, new MariaDbServerVersion(new Version(10, 4, 0)))
            .Options;
        return new ApplicationDbContext(options);
    }
}
