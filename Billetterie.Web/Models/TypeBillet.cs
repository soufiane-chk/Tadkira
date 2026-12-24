using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Billetterie.Web.Models;

/// <summary>
/// Catégorie de billet d'un événement (Standard, VIP, Étudiant...) avec son prix et son quota de places.
/// </summary>
public class TypeBillet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(60)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Range(0, 100000, ErrorMessage = "Le prix doit être compris entre 0 et 100 000 MAD.")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Prix { get; set; }

    [Range(1, 100000, ErrorMessage = "Le quota doit être d'au moins 1 place.")]
    public int Quota { get; set; }

    /// <summary>Nombre maximum de billets de ce type par commande.</summary>
    [Range(1, 20)]
    public int MaxParCommande { get; set; } = 6;

    public int EvenementId { get; set; }
    public Evenement? Evenement { get; set; }

    public ICollection<Billet> Billets { get; set; } = new List<Billet>();
}
