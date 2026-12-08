namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class AccountHolderSummaryDto
    {
        public required string ClientId { get; set; }
        public required string FullName { get; set; }
    }
}