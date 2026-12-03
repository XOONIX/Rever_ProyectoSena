using System.Net;
using System.Net.Mail;

namespace Extensions
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to_email, string subject, string body);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string to_email, string subject, string body)
        {
            var server = _configuration["SmtpSettings:Server"];
            var port = int.Parse(_configuration["SmtpSettings:Port"] ?? "587");
            var sender_email = _configuration["SmtpSettings:SenderEmail"];
            var sender_name = _configuration["SmtpSettings:SenderName"];
            var password = _configuration["SmtpSettings:Password"];

            using (var smtp_client = new SmtpClient(server, port))
            {
                smtp_client.Credentials = new NetworkCredential(sender_email, password);
                smtp_client.EnableSsl = true;

                var mail_message = new MailMessage
                {
                    From = new MailAddress(sender_email!, sender_name),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true 
                };

                mail_message.To.Add(to_email);

                await smtp_client.SendMailAsync(mail_message);
            }
        }
    }
}