namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class AccountResultDto
    {
        public bool Succeeded { get; init; }
        public required string Message { get; init; } = string.Empty;

        public static AccountResultDto Success(string message = "") =>
            new() { Succeeded = true, Message = message };
        public static AccountResultDto Failure(string message) =>
            new() { Succeeded = false, Message = message };
    }
}