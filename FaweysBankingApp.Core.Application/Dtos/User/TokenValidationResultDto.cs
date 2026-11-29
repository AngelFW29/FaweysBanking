namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public enum TokenValidationStatus
    { Valid = 1, Invalid = 2, Used = 3, Expired = 4 }

    public record TokenValidationResultDto(TokenValidationStatus Status, string? UserId = null, int? TokenId = null);
}