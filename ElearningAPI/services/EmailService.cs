using System.Net;
using System.Net.Mail;

namespace ElearningAPI.Services
{
    public class EmailService
    {
        public async Task SendEmailAsync(string to, string subject, string body)
        {
            var smtpClient = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                Credentials = new NetworkCredential("TON_EMAIL@gmail.com", "TON_MOT_DE_PASSE_APPLICATION"),
                EnableSsl = true
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress("TON_EMAIL@gmail.com"),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };

            mailMessage.To.Add(to);

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}