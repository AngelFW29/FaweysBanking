namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IEmailService
{
    Task<bool> SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default);
}