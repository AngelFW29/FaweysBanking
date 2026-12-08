namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class MainAccountDto
    {
        public string AccountNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public bool IsPrincipal { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}