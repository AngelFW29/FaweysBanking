namespace FaweysBankingApp.Core.Application.Dtos.Client
{
    public sealed class ClientSelectionDto
    {
        public string ClientId { get; set; } = string.Empty;
        public string IdCard { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal TotalDebt { get; set; }
    }
}
