namespace FaweysBankingApp.Core.Application.Dtos.Client
{
    public sealed class ClientSummaryDto
    {
        public string ClientId { get; set; } = string.Empty;
        public string IdCard { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }

        public string FullName => $"{FirstName} {LastName}".Trim();
    }
}
