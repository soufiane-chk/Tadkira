using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Billetterie.Web.Models;

public class Evenement
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire."), StringLength(150)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire."), StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le lieu est obligatoire."), StringLength(150)]
    public string Lieu { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ville est obligatoire."), StringLength(80)]
    public string Ville { get; set; } = string.Empty;

    public CategorieEvenement Categorie { get; set; }

    [Display(Name = "Date et heure")]
    public DateTime DateDebut { get; set; }

    /// <summary>Chemin relatif de l'affiche (ex. /uploads/xxx.jpg), facultatif.</summary>
    [StringLength(300)]
    public string? ImageUrl { get; set; }

    /// <summary>Un événement non publié n'est visible que par son organisateur et l'admin.</summary>
    public bool EstPublie { get; set; } = true;

    public DateTime DateCreation { get; set; } = DateTime.Now;

    [Required]
    public string OrganisateurId { get; set; } = string.Empty;
    public Utilisateur? Organisateur { get; set; }

    public ICollection<TypeBillet> TypesBillets { get; set; } = new List<TypeBillet>();

    [NotMapped]
    public bool EstPasse => DateDebut < DateTime.Now;
}
