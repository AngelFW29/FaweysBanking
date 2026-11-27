namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ICurrentUserService
    {
        string? UserId { get; }
        string? UserName { get; }
        string Role { get; }
        string? CorrelationId { get; }
    }
}
