namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IEmailService
{
    Task<bool> TrySendAsync(string to, string subject, string htmlBody);
}