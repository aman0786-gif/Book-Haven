using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace Ecommerce_Book_Project.Utility
{
    public class EmailSender : IEmailSender
    {
        private readonly EmailSettings _emailSettings;

        public EmailSender(IOptions<EmailSettings> emailSettings)
        {
            _emailSettings = emailSettings.Value;
        }

        public async Task SendEmailAsync(
            string email,
            string subject,
            string htmlMessage)
        {
            if (string.IsNullOrWhiteSpace(email))
                throw new ArgumentException("Recipient email is required.");

            string fromAddress = !string.IsNullOrWhiteSpace(_emailSettings.FromEmail)
                ? _emailSettings.FromEmail
                : _emailSettings.UsernameEmail;

            string senderName = !string.IsNullOrWhiteSpace(_emailSettings.SenderName)
                ? _emailSettings.SenderName
                : "Book Haven";

            using MailMessage mailMessage = new MailMessage
            {
                From = new MailAddress(fromAddress, senderName),
                Subject = $"{senderName}: {subject}",
                Body = htmlMessage,
                IsBodyHtml = true,
                Priority = MailPriority.High
            };

            mailMessage.To.Add(email.Trim());

            using SmtpClient smtpClient = new SmtpClient(
                _emailSettings.PrimaryDomain,
                _emailSettings.PrimaryPort)
            {
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(
                    _emailSettings.UsernameEmail,
                    _emailSettings.UsernamePassword),
                EnableSsl = true
            };

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
