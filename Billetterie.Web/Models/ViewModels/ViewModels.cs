using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Billetterie.Web.Models.ViewModels;

// ---------------- Comptes ----------------

public class ConnexionVM
{
    [Required(ErrorMessage = "L'email est obligatoire."), EmailAddress(ErrorMessage = "Email invalide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire."), DataType(DataType.Password)]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [Display(Name = "Rester connecté")]
    public bool SeSouvenir { get; set; }

    public string? ReturnUrl { get; set; }
}

public class InscriptionVM
{
    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    [Display(Name = "Nom complet (ou nom de l'organisation)")]
    public string NomComplet { get; set; } = string.Empty;

    [Required(ErrorMessage = "L'email est obligatoire."), EmailAddress(ErrorMessage = "Email invalide.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le mot de passe est obligatoire."), DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Au moins 8 caractères.")]
    [Display(Name = "Mot de passe")]
    public string MotDePasse { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(MotDePasse), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le mot de passe")]
    public string ConfirmerMotDePasse { get; set; } = string.Empty;

    [Display(Name = "Je veux organiser et vendre des billets pour mes événements")]
    public bool EstOrganisateur { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ProfilVM
{
    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(100)]
    [Display(Name = "Nom complet")]
    public string NomComplet { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numéro de téléphone invalide."), StringLength(30)]
    [Display(Name = "Téléphone")]
    public string? Telephone { get; set; }
}

public class ChangerMotDePasseVM
{
    [Required, DataType(DataType.Password), StringLength(100)]
    [Display(Name = "Mot de passe actuel")]
    public string Actuel { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Au moins 8 caractères.")]
    [Display(Name = "Nouveau mot de passe")]
    public string Nouveau { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Nouveau), ErrorMessage = "Les mots de passe ne correspondent pas.")]
    [Display(Name = "Confirmer le nouveau mot de passe")]
    public string Confirmation { get; set; } = string.Empty;
}

// ---------------- Catalogue ----------------

public class EvenementCarteVM
{
    public Evenement Evenement { get; set; } = null!;
    public decimal? PrixMin { get; set; }
    public int PlacesTotales { get; set; }
    public int PlacesRestantes { get; set; }
    public bool Complet => PlacesTotales > 0 && PlacesRestantes <= 0;
}

public class CatalogueVM
{
    public List<EvenementCarteVM> Evenements { get; set; } = new();
    public string? Recherche { get; set; }
    public string? Ville { get; set; }
    public CategorieEvenement? Categorie { get; set; }
    public bool InclurePasses { get; set; }
    public List<string> Villes { get; set; } = new();
}

public class TypeBilletDispoVM
{
    public TypeBillet Type { get; set; } = null!;
    public int Restantes { get; set; }
}

public class DetailsEvenementVM
{
    public Evenement Evenement { get; set; } = null!;
    public List<TypeBilletDispoVM> Types { get; set; } = new();
    public bool PeutGerer { get; set; }
}

// ---------------- Achat ----------------

public class LignePanierVM
{
    public int TypeBilletId { get; set; }
    public string Nom { get; set; } = string.Empty;
    public decimal Prix { get; set; }
    public int Quantite { get; set; }
    public decimal SousTotal => Prix * Quantite;
}

public class PaiementVM
{
    public int EvenementId { get; set; }

    /// <summary>Quantité choisie par type de billet (clé = Id du type).</summary>
    public Dictionary<int, int> Quantites { get; set; } = new();

    [Required(ErrorMessage = "Indiquez le nom qui figurera sur les billets."), StringLength(100)]
    [Display(Name = "Nom sur les billets")]
    public string NomParticipant { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le numéro de carte est obligatoire.")]
    [RegularExpression(@"^[\d ]{16,23}$", ErrorMessage = "16 chiffres attendus.")]
    [Display(Name = "Numéro de carte (simulé)")]
    public string NumeroCarte { get; set; } = string.Empty;

    [Required(ErrorMessage = "Obligatoire."), RegularExpression(@"^(0[1-9]|1[0-2])\/\d{2}$", ErrorMessage = "Format MM/AA.")]
    public string Expiration { get; set; } = string.Empty;

    [Required(ErrorMessage = "Obligatoire."), RegularExpression(@"^\d{3}$", ErrorMessage = "3 chiffres.")]
    public string Cvc { get; set; } = string.Empty;

    // Affichage uniquement
    public Evenement? Evenement { get; set; }
    public List<LignePanierVM> Lignes { get; set; } = new();
    public decimal Total => Lignes.Sum(l => l.SousTotal);
}

// ---------------- Gestion des événements ----------------

public class EvenementFormVM
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire."), StringLength(150)]
    public string Titre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La description est obligatoire."), StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le lieu est obligatoire."), StringLength(150)]
    [Display(Name = "Lieu (salle, adresse)")]
    public string Lieu { get; set; } = string.Empty;

    [Required(ErrorMessage = "La ville est obligatoire."), StringLength(80)]
    public string Ville { get; set; } = string.Empty;

    [Display(Name = "Catégorie")]
    public CategorieEvenement Categorie { get; set; }

    [Required(ErrorMessage = "La date est obligatoire.")]
    [Display(Name = "Date et heure")]
    public DateTime? DateDebut { get; set; }

    [Display(Name = "Publier (visible par le public)")]
    public bool EstPublie { get; set; } = true;

    [Display(Name = "Affiche (JPG, PNG ou WEBP, 3 Mo max.)")]
    public IFormFile? Affiche { get; set; }

    public string? ImageUrlActuelle { get; set; }

    [Display(Name = "Supprimer l'affiche actuelle")]
    public bool SupprimerAffiche { get; set; }
}

public class TypeBilletFormVM
{
    public int? Id { get; set; }
    public int EvenementId { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire."), StringLength(60)]
    public string Nom { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Range(0, 100000, ErrorMessage = "Prix entre 0 et 100 000.")]
    [Display(Name = "Prix (MAD)")]
    public decimal Prix { get; set; }

    [Range(1, 100000, ErrorMessage = "Au moins 1 place.")]
    [Display(Name = "Nombre de places")]
    public int Quota { get; set; } = 100;

    [Range(1, 20, ErrorMessage = "Entre 1 et 20.")]
    [Display(Name = "Max. par commande")]
    public int MaxParCommande { get; set; } = 6;
}

public class LigneGestionTypeVM
{
    public TypeBillet Type { get; set; } = null!;
    public int Vendus { get; set; }
}

public class ModifierEvenementVM
{
    public EvenementFormVM Form { get; set; } = new();
    public List<LigneGestionTypeVM> Types { get; set; } = new();
    public TypeBilletFormVM NouveauType { get; set; } = new();
}

public class LigneMesEvenementsVM
{
    public Evenement Evenement { get; set; } = null!;
    public int Vendus { get; set; }
    public int Capacite { get; set; }
    public decimal Recettes { get; set; }
    public int Scannes { get; set; }
}

// ---------------- Tableau de bord ----------------

public class TableauDeBordVM
{
    public int? EvenementId { get; set; }
    public List<Evenement> EvenementsDisponibles { get; set; } = new();

    public decimal Recettes { get; set; }
    public int BilletsVendus { get; set; }
    public int Capacite { get; set; }
    public int BilletsScannes { get; set; }
    public int Commandes { get; set; }
    public int CommandesAnnulees { get; set; }

    public double TauxRemplissage => Capacite == 0 ? 0 : 100.0 * BilletsVendus / Capacite;
    public double TauxPresence => BilletsVendus == 0 ? 0 : 100.0 * BilletsScannes / BilletsVendus;
    public decimal PanierMoyen => Commandes == 0 ? 0 : Recettes / Commandes;

    // Données des graphiques
    public List<string> JoursLabels { get; set; } = new();
    public List<int> VentesParJour { get; set; } = new();
    public List<decimal> RecettesParJour { get; set; } = new();
    public List<string> TypesLabels { get; set; } = new();
    public List<int> VentesParType { get; set; } = new();
    public List<string> EvenementsLabels { get; set; } = new();
    public List<decimal> RecettesParEvenement { get; set; } = new();

    public List<LigneMesEvenementsVM> Classement { get; set; } = new();
    public List<Commande> DernieresCommandes { get; set; } = new();
}

// ---------------- Scan ----------------

public class ScanVM
{
    public int? EvenementId { get; set; }
    public List<Evenement> Evenements { get; set; } = new();
    public int Scannes { get; set; }
    public int Vendus { get; set; }
}

public class ResultatScanDto
{
    /// <summary>ok, deja_utilise, annule, inconnu, autre_evenement, interdit, trop_tot, trop_tard</summary>
    public string Statut { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Participant { get; set; }
    public string? TypeBillet { get; set; }
    public string? Evenement { get; set; }
    public string? Code { get; set; }
    public string? Detail { get; set; }
    public int? Scannes { get; set; }
}

// ---------------- Admin ----------------

public class LigneUtilisateurVM
{
    public Utilisateur Utilisateur { get; set; } = null!;
    public string Role { get; set; } = string.Empty;
    public int NbCommandes { get; set; }
    public int NbEvenements { get; set; }
}
