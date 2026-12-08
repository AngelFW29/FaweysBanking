using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class LoginResultDto
    {
        public bool Succeeded { get; init; }
        public string? ErrorMessage { get; init; }
        public Roles? Role { get; init; }

        public static LoginResultDto Success(Roles role) =>
            new() { Succeeded = true, Role = role };
        public static LoginResultDto Failure(string errorMessage) =>
            new() { Succeeded = false, ErrorMessage = errorMessage };
    }
}