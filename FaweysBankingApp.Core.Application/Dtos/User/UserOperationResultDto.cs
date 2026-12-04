namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class UserOperationResultDto
    {
        public bool Succeeded { get; init; }
        public IReadOnlyList<string> Errors { get; init; } = [];
        public string? Warning { get; init; }

        public static UserOperationResultDto Success(string? warning = null) =>
            new() { Succeeded = true, Warning = warning };

        public static UserOperationResultDto Failure(IEnumerable<string> errors) =>
            new() { Succeeded = false, Errors = errors.ToList() };
    }
}