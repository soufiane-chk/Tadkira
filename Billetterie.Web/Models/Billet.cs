using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Billetterie.Web.Models;

public class Billet
{
    public int Id { get; set; }

    /// <summary>Code unique et imprévisible contenu dans le QR code.</summary>
    [Required, StringLength(40)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string NomParticipant { get; set; } = string.Empty;

    /// <summary>Prix payé au moment de l'achat (le prix du type peut changer ensuite).</summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal PrixPaye { get; set; }

    public StatutBillet Statut { get; set; } = StatutBillet.Valide;

    public DateTime? DateUtilisation { get; set; }

    [StringLength(100)]
    public string? ScannePar { get; set; }

    public int CommandeId { get; set; }
    public Commande? Commande { get; set; }

    public int TypeBilletId { get; set; }
    public TypeBillet? TypeBillet { get; set; }
}
