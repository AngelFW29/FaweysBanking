using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FaweysBankingApp.Infrastructure.Shared.Services
{
    public class EmailService : IEmailService
    {
        private readonly MailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<MailSettings> settings, ILogger<EmailService> logger)
        {
            _settings = settings.Value;
            _logger = logger;
        }
        public async Task<bool> SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            // Short-circuit: si SMTP no está configurado, no intentar conectar.
            // Se loguea warning y se devuelve false. La operación de negocio NO falla.
            if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
            {
                _logger.LogWarning("SMTP no configurado (SmtpHost vacío). Correo a {To} con asunto '{Subject}' omitido.", to, subject);
                return false;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.DisplayName, _settings.EmailFrom));
                message.To.Add(MailboxAddress.Parse(to));
                message.Subject = subject;
                message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort,
                    SecureSocketOptions.StartTlsWhenAvailable, cancellationToken);
                await client.AuthenticateAsync(_settings.SmtpUser, _settings.SmtpPass, cancellationToken);
                await client.SendAsync(message, cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);

                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "The email '{Subject}' could not be sent.", subject);
                return false;
            }
        }
    }
}