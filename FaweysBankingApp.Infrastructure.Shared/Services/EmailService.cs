using System.Net;
using System.Net.Mail;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Settings;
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

        public async Task<bool> TrySendAsync(string to, string subject, string htmlBody)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(to)) return true;
                if (string.IsNullOrWhiteSpace(_settings.Host))
                {
                    _logger.LogWarning("MailSettings.Host no configurado. Correo a {To} omitido.", to);
                    return false;
                }

                using var client = new SmtpClient(_settings.Host, _settings.Port)
                {
                    Credentials = new NetworkCredential(_settings.User, _settings.Password),
                    EnableSsl = _settings.UseSsl
                };
                using var message = new MailMessage(_settings.From, to, subject, htmlBody)
                {
                    IsBodyHtml = true
                };
                await client.SendMailAsync(message);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo enviar correo a {To}", to);
                return false;
            }
        }
    }
}