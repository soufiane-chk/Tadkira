using System.Text;
using System.Text.Encodings.Web;
using Billetterie.Web.Data;
using Billetterie.Web.Models;

namespace Billetterie.Web.Services;

public interface IEmailService
{
    /// <summary>Prépare l'email de confirmation d'achat (enregistré au prochain SaveChanges).</summary>
    void ConfirmationCommande(Commande commande, Utilisateur client, Evenement evenement);

    /// <summary>Prépare l'email de confirmation d'annulation.</summary>
    void AnnulationCommande(Commande commande, Utilisateur client, Evenement evenement);
}

/// <summary>
/// Envoi d'emails SIMULÉ : les messages sont stockés dans la table EmailsSimules
/// et visibles dans « Ma boîte mail ». Pour un vrai envoi, il suffirait de remplacer
/// cette classe par une implémentation SMTP (System.Net.Mail.SmtpClient).
/// </summary>
public class EmailService : IEmailService
{
    private readonly ApplicationDbContext _db;
    private readonly HtmlEncoder _html = HtmlEncoder.Default;

    public EmailService(ApplicationDbContext db) => _db = db;

    public void ConfirmationCommande(Commande commande, Utilisateur client, Evenement evenement)
    {
        var sb = new StringBuilder();
        sb.Append($"<p>Bonjour {_html.Encode(client.NomComplet)},</p>");
        sb.Append($"<p>Merci pour votre achat ! Votre commande <strong>{commande.Reference}</strong> est confirmée.</p>");
        sb.Append($"<p><strong>{_html.Encode(evenement.Titre)}</strong><br>");
        sb.Append($"{_html.Encode(Format.DateLongue(evenement.DateDebut))}<br>");
        sb.Append($"{_html.Encode(evenement.Lieu)}, {_html.Encode(evenement.Ville)}</p>");
        sb.Append("<table style=\"border-collapse:collapse;width:100%\">");
        sb.Append("<tr><th align=\"left\">Billet</th><th align=\"left\">Catégorie</th><th align=\"right\">Prix</th></tr>");
        foreach (var b in commande.Billets)
        {
            sb.Append($"<tr><td><code>{b.Code}</code></td><td>{_html.Encode(b.TypeBillet?.Nom ?? "")}</td>");
            sb.Append($"<td align=\"right\">{Format.Prix(b.PrixPaye)}</td></tr>");
        }
        sb.Append($"<tr><td colspan=\"2\"><strong>Total</strong></td><td align=\"right\"><strong>{Format.Montant(commande.MontantTotal)}</strong></td></tr>");
        sb.Append("</table>");
        sb.Append("<p>Vos billets sont joints à ce message au format PDF. Présentez le QR code à l'entrée.</p>");
        sb.Append("<p>À bientôt,<br>L'équipe Tadkira</p>");

        _db.EmailsSimules.Add(new EmailSimule
        {
            Destinataire = client.Email ?? "",
            Sujet = $"Vos billets pour « {evenement.Titre} » — {commande.Reference}",
            CorpsHtml = sb.ToString(),
            Commande = commande,
            DateEnvoi = DateTime.Now
        });
    }

    public void AnnulationCommande(Commande commande, Utilisateur client, Evenement evenement)
    {
        var corps =
            $"<p>Bonjour {_html.Encode(client.NomComplet)},</p>" +
            $"<p>Votre commande <strong>{commande.Reference}</strong> pour « {_html.Encode(evenement.Titre)} » a bien été annulée.</p>" +
            $"<p>Le remboursement de <strong>{Format.Montant(commande.MontantTotal)}</strong> sera effectué sur votre carte se terminant par {commande.CarteDerniersChiffres ?? "****"} (simulation).</p>" +
            "<p>Les billets correspondants ne sont plus valables.</p><p>L'équipe Tadkira</p>";

        _db.EmailsSimules.Add(new EmailSimule
        {
            Destinataire = client.Email ?? "",
            Sujet = $"Annulation de votre commande {commande.Reference}",
            CorpsHtml = corps,
            DateEnvoi = DateTime.Now
        });
    }
}
