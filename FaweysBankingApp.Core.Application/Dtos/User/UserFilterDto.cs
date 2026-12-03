using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class UserFilterDto
    {
        public Roles? Role { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }
}