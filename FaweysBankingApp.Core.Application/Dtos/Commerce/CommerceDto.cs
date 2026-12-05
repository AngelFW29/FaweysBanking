namespace FaweysBankingApp.Core.Application.Dtos.Commerce
{
    public class CommerceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string Rnc { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool HasAssociatedUser { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}