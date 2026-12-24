using System.ComponentModel.DataAnnotations;

namespace Billetterie.Web.Models;

/// <summary>
/// Email "envoyé" par l'application. Aucun vrai email ne part :
/// le message est enregistré en base et consultable dans la boîte mail simulée.
/// </summary>
public class EmailSimule
{
    public int Id { get; set; }

    [Required, StringLength(256)]
    public string Destinataire { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Sujet { get; set; } = string.Empty;

    [Required]
    public string CorpsHtml { get; set; } = string.Empty;

    public DateTime DateEnvoi { get; set; } = DateTime.Now;

    public bool EstLu { get; set; }

    /// <summary>Commande liée : permet d'afficher les billets PDF en pièces jointes.</summary>
    public int? CommandeId { get; set; }
    public Commande? Commande { get; set; }
}
