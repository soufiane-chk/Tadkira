using Billetterie.Web.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Billetterie.Web.Services;

public interface IBilletPdfService
{
    /// <summary>
    /// PDF avec un billet par page. Chaque billet doit être chargé avec
    /// TypeBillet → Evenement et Commande.
    /// </summary>
    byte[] Generer(IEnumerable<Billet> billets);
}

public class BilletPdfService : IBilletPdfService
{
    private const string Indigo = "#1D1D1F";
    private const string Safran = "#2997FF";

    private readonly IQrCodeService _qr;

    public BilletPdfService(IQrCodeService qr) => _qr = qr;

    public byte[] Generer(IEnumerable<Billet> billets)
    {
        var liste = billets.ToList();

        return Document.Create(document =>
        {
            foreach (var billet in liste)
            {
                var type = billet.TypeBillet!;
                var ev = type.Evenement!;
                var qrPng = _qr.GenererPng(billet.Code, 20);

                document.Page(page =>
                {
                    page.Size(PageSizes.A5.Landscape());
                    page.Margin(24);
                    page.DefaultTextStyle(s => s.FontSize(11).FontColor(Colors.Grey.Darken3));

                    page.Content().Border(1).BorderColor(Colors.Grey.Lighten1).Row(row =>
                    {
                        // Partie gauche : informations de l'événement
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Background(Indigo).PaddingVertical(14).PaddingHorizontal(20).Column(entete =>
                            {
                                entete.Item().Text("TADKIRA · BILLET ÉLECTRONIQUE")
                                      .FontSize(9).FontColor(Safran).Bold().LetterSpacing(0.1f);
                                entete.Item().PaddingTop(4).Text(ev.Titre)
                                      .FontSize(20).FontColor(Colors.White).Bold();
                            });

                            col.Item().Padding(20).Column(infos =>
                            {
                                infos.Spacing(8);
                                Ligne(infos, "Date", Format.DateLongue(ev.DateDebut));
                                Ligne(infos, "Lieu", $"{ev.Lieu}, {ev.Ville}");
                                Ligne(infos, "Participant", billet.NomParticipant);
                                Ligne(infos, "Catégorie", $"{type.Nom} — {Format.Prix(billet.PrixPaye)}");
                                Ligne(infos, "Commande", billet.Commande?.Reference ?? "-");
                            });

                            col.Item().PaddingHorizontal(20).PaddingBottom(14).Text(
                                "Présentez ce QR code à l'entrée (imprimé ou sur votre téléphone). " +
                                "Chaque billet ne peut être scanné qu'une seule fois.")
                                .FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                        });

                        // Partie droite : talon avec le QR code
                        row.ConstantItem(190).BorderLeft(1).BorderColor(Colors.Grey.Lighten1)
                           .Background(Colors.Grey.Lighten4).Padding(18).Column(talon =>
                        {
                            talon.Item().AlignCenter().Text("SCANNEZ-MOI").FontSize(9).Bold().FontColor(Indigo);
                            talon.Item().PaddingVertical(8).Image(qrPng).FitWidth();
                            talon.Item().AlignCenter().Text(billet.Code).FontSize(10).Bold().FontColor(Indigo);
                            if (billet.Statut != StatutBillet.Valide)
                            {
                                talon.Item().PaddingTop(6).AlignCenter()
                                     .Text(billet.Statut.NomAffiche().ToUpper()).FontSize(12).Bold().FontColor(Colors.Red.Medium);
                            }
                        });
                    });
                });
            }
        }).GeneratePdf();
    }

    private static void Ligne(ColumnDescriptor col, string libelle, string valeur)
    {
        col.Item().Text(t =>
        {
            t.Span(libelle.ToUpper() + "   ").FontSize(8).Bold().FontColor(Colors.Grey.Medium);
            t.Span(valeur).FontSize(12).SemiBold();
        });
    }
}
