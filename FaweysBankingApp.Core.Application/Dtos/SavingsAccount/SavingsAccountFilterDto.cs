using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.SavingsAccount
{
    public sealed class SavingsAccountFilterDto
    {
        public int Page { get; set; } = PaginationDefaults.DefaultPage;
        public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
        public string? IdCard { get; set; }
        public SavingsAccountStatusFilter? StatusFilter { get; set; }
        public AccountType? AccountType { get; set; }
    }
}
