using FaweysBankingApp.Core.Domain.Common;

namespace FaweysBankingApp.Core.Domain.Entities
{
    public class Commerce : BasicEntity<int>
    {
        public required string Name { get; set; }
        public string? Description { get; set; }
        public required string Email { get; set; }
        public required string PhoneNumber { get; set; }
        public required string Rnc { get; set; }
        public bool IsActive { get; set; } = true;
        public required string CreatedByUserId { get; set; }
        public string? UserId { get; set; }
    }
}