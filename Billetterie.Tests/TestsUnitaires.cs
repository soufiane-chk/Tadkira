using System.ComponentModel.DataAnnotations;
using System.Text;
using Billetterie.Web.Models;
using Billetterie.Web.Models.ViewModels;
using Billetterie.Web.Services;
using QuestPDF.Infrastructure;

namespace Billetterie.Tests;

public class TestsUnitaires
{
    [Theory]
    [InlineData(-31, "trop_tot")]
    [InlineData(-30, null)]
    [InlineData(0, null)]
    [InlineData(360, null)]
    [InlineData(361, "trop_tard")]
    public void FenetreScan_RespecteLesBornes(int minutes, string? attendu)
    {
        var debut = new DateTime(2026, 12, 25, 20, 0, 0);
        Assert.Equal(attendu, FenetreScan.Refus(debut, debut.AddMinutes(minutes)));
    }

    [Fact]
    public void Affiche_RefuseFichierRenommeEtPngTronque()
    {
        var png = new QrCodeService().GenererPng("TEST-TADKIRA");
        Assert.True(ValidationAffiche.EstImageCompatible(png, ".png"));
        Assert.False(ValidationAffiche.EstImageCompatible(png, ".jpg"));
        Assert.False(ValidationAffiche.EstImageCompatible(png[..^5], ".png"));
        Assert.False(ValidationAffiche.EstImageCompatible(Encoding.UTF8.GetBytes("<html>Fausse image</html>"), ".png"));
        Assert.False(ValidationAffiche.EstImageCompatible(png, ".svg"));
    }

    [Fact]
    public void Affiche_RespecteImagePersonnaliseeEtIllustrationLocale()
    {
        var ev = new Evenement { Categorie = CategorieEvenement.Sport };
        Assert.Equal("/images/evenements/sport.jpg", CarteHelper.Affiche(ev));
        ev.ImageUrl = "/uploads/affiche.jpg";
        Assert.Equal("/uploads/affiche.jpg", CarteHelper.Affiche(ev));
    }

    [Fact]
    public void CodesBillets_FormatEtUnicite()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => GenerateurCodes.CodeBillet()).ToArray();
        Assert.All(codes, code => Assert.Matches("^TK-[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}$", code));
        Assert.Equal(codes.Length, codes.Distinct().Count());
    }

    [Fact]
    public void ReferenceCommande_ContientLaDate()
    {
        Assert.Matches("^CMD-20261218-[A-HJ-NP-Z2-9]{6}$",
            GenerateurCodes.ReferenceCommande(new DateTime(2026, 12, 18)));
    }

    [Fact]
    public void QrCode_EstUnPng()
    {
        var bytes = new QrCodeService().GenererPng(GenerateurCodes.CodeBillet());
        Assert.True(bytes.Length > 100);
        Assert.Equal(new byte[] {137, 80, 78, 71, 13, 10, 26, 10}, bytes[..8]);
    }

    [Fact]
    public void Pdf_EstUnDocumentGenere()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var billet = new Billet
        {
            Code = GenerateurCodes.CodeBillet(), NomParticipant = "Sara Test", PrixPaye = 100,
            Commande = new Commande { Reference = "CMD-TEST" },
            TypeBillet = new TypeBillet
            {
                Nom = "Standard",
                Evenement = new Evenement { Titre = "Concert test", Lieu = "Salle", Ville = "Rabat", DateDebut = DateTime.Now.AddDays(3) }
            }
        };
        var pdf = new BilletPdfService(new QrCodeService()).Generer(new[] { billet });
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf[..5]));
        Assert.True(pdf.Length > 1000);
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(100, 80, 40, 80)]
    [InlineData(50, 50, 25, 100)]
    public void TableauDeBord_CalculeRemplissage(int capacite, int vendus, int scannes, double taux)
    {
        var vm = new TableauDeBordVM { Capacite = capacite, BilletsVendus = vendus, BilletsScannes = scannes };
        Assert.Equal(taux, vm.TauxRemplissage);
        Assert.Equal(vendus == 0 ? 0 : 50, vm.TauxPresence);
    }

    [Theory]
    [InlineData(-1, 10, 6, false)]
    [InlineData(100, 0, 6, false)]
    [InlineData(100, 10, 21, false)]
    [InlineData(0, 10, 6, true)]
    public void TypeBillet_ValidePrixEtQuotas(int prix, int quota, int maximum, bool attendu)
    {
        var vm = new TypeBilletFormVM { Nom = "Standard", Prix = prix, Quota = quota, MaxParCommande = maximum };
        Assert.Equal(attendu, Validator.TryValidateObject(vm, new ValidationContext(vm), new List<ValidationResult>(), true));
    }

    [Fact]
    public void FormatPrix_GereLaGratuite()
    {
        Assert.Equal("Gratuit", Format.Prix(0));
        Assert.Contains("MAD", Format.Prix(120.5m));
    }

    [Fact]
    public void ModelProfil_RefuseNomVide()
    {
        var vm = new ProfilVM();
        Assert.False(Validator.TryValidateObject(vm, new ValidationContext(vm), new List<ValidationResult>(), true));
    }
}
