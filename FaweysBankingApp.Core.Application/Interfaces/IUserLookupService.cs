namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IUserLookupService
{
    Task<string?> GetEmailAsync(string userId);
    Task<string?> GetFullNameAsync(string userId);
}