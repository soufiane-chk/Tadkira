using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Billetterie.Web.Models;

public class Commande
{
    public int Id { get; set; }

    /// <summary>Référence lisible, ex. CMD-20261207-4F8A2C.</summary>
    [Required, StringLength(30)]
    public string Reference { get; set; } = string.Empty;

    public DateTime DateCommande { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(10,2)")]
    public decimal MontantTotal { get; set; }

    public StatutCommande Statut { get; set; } = StatutCommande.Payee;

    /// <summary>Paiement simulé : on ne garde que les 4 derniers chiffres saisis.</summary>
    [StringLength(4)]
    public string? CarteDerniersChiffres { get; set; }

    [Required]
    public string UtilisateurId { get; set; } = string.Empty;
    public Utilisateur? Utilisateur { get; set; }

    public ICollection<Billet> Billets { get; set; } = new List<Billet>();
}
