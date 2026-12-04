namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(string userId, string userName, string role);
    }
}