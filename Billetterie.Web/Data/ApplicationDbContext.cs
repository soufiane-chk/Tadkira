using Billetterie.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Billetterie.Web.Data;

public class ApplicationDbContext : IdentityDbContext<Utilisateur>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Evenement> Evenements => Set<Evenement>();
    public DbSet<TypeBillet> TypesBillets => Set<TypeBillet>();
    public DbSet<Commande> Commandes => Set<Commande>();
    public DbSet<Billet> Billets => Set<Billet>();
    public DbSet<EmailSimule> EmailsSimules => Set<EmailSimule>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Evenement>(e =>
        {
            e.HasOne(x => x.Organisateur)
             .WithMany(u => u.EvenementsOrganises)
             .HasForeignKey(x => x.OrganisateurId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.DateDebut);
        });

        builder.Entity<TypeBillet>(t =>
        {
            t.HasOne(x => x.Evenement)
             .WithMany(ev => ev.TypesBillets)
             .HasForeignKey(x => x.EvenementId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Commande>(c =>
        {
            c.HasIndex(x => x.Reference).IsUnique();
            c.HasOne(x => x.Utilisateur)
             .WithMany(u => u.Commandes)
             .HasForeignKey(x => x.UtilisateurId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Billet>(b =>
        {
            b.HasIndex(x => x.Code).IsUnique();
            b.HasOne(x => x.Commande)
             .WithMany(c => c.Billets)
             .HasForeignKey(x => x.CommandeId)
             .OnDelete(DeleteBehavior.Cascade);
            // On ne peut pas supprimer un type de billet déjà vendu.
            b.HasOne(x => x.TypeBillet)
             .WithMany(t => t.Billets)
             .HasForeignKey(x => x.TypeBilletId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EmailSimule>(m =>
        {
            m.HasIndex(x => x.Destinataire);
            m.HasOne(x => x.Commande)
             .WithMany()
             .HasForeignKey(x => x.CommandeId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
