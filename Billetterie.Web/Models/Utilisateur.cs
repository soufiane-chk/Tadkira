using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Billetterie.Web.Models;

/// <summary>
/// Utilisateur de l'application (hérite des champs d'Identity : email, mot de passe haché, etc.).
/// Rôles possibles : Admin, Organisateur, Participant.
/// </summary>
public class Utilisateur : IdentityUser
{
    [Required, StringLength(100)]
    public string NomComplet { get; set; } = string.Empty;

    public DateTime DateInscription { get; set; } = DateTime.Now;

    public ICollection<Evenement> EvenementsOrganises { get; set; } = new List<Evenement>();
    public ICollection<Commande> Commandes { get; set; } = new List<Commande>();
}
