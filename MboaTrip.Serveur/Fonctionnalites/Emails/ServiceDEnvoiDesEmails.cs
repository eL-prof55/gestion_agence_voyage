using System.Net;
using System.Net.Mail;

namespace MboaTrip.Serveur.Fonctionnalites.Emails;

public class ServiceDEnvoiDesEmails
{
    private readonly ParametresDesEmails parametres;
    private readonly ILogger<ServiceDEnvoiDesEmails> journal;

    public ServiceDEnvoiDesEmails(ParametresDesEmails parametres, ILogger<ServiceDEnvoiDesEmails> journal)
    {
        this.parametres = parametres;
        this.journal = journal;
    }

    public bool EstConfigure => parametres.EstConfigure;

    public int NombreDeDestinataires => parametres.Destinataires.Count;

    public async Task<string?> EnvoyerAuxResponsablesAsync(string sujet, string corpsHtml, byte[]? pieceJointe, string nomDeLaPieceJointe)
    {
        if (!parametres.EstConfigure)
            return "L'envoi d'e-mails n'est pas configuré sur le serveur (section « Email » de appsettings.json).";

        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(parametres.AdresseDeLExpediteur, parametres.NomDeLExpediteur),
                Subject = sujet,
                Body = corpsHtml,
                IsBodyHtml = true
            };
            foreach (string destinataire in parametres.Destinataires)
                message.To.Add(destinataire);

            using var fluxDeLaPieceJointe = pieceJointe is null ? null : new MemoryStream(pieceJointe);
            if (fluxDeLaPieceJointe is not null)
                message.Attachments.Add(new Attachment(fluxDeLaPieceJointe, nomDeLaPieceJointe, "application/pdf"));

            using var clientSmtp = new SmtpClient(parametres.ServeurSmtp, parametres.Port)
            {
                EnableSsl = parametres.UtiliserSsl,
                Credentials = new NetworkCredential(parametres.Utilisateur, parametres.MotDePasse)
            };
            await clientSmtp.SendMailAsync(message);
            return null;
        }
        catch (Exception erreur) when (erreur is SmtpException or FormatException or InvalidOperationException)
        {
            journal.LogWarning(erreur, "Échec de l'envoi de l'e-mail « {Sujet} »", sujet);
            return $"L'e-mail n'a pas pu partir : {erreur.Message}";
        }
    }
}
