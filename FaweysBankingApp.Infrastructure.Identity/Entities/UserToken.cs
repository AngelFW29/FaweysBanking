using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;

namespace FaweysBankingApp.Infrastructure.Identity.Entities
{
    public class UserToken : BasicEntity<int>
    {
        public required string Token { get; set; }
        public TokenType Type { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsUsed { get; set; }

        public required string UserId { get; set; }
        public AppUser? User { get; set; }
    }
}