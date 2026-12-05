namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class CommerceUserDto : UserDto
    {
        public int? CommerceId { get; set; }
        public string? CommerceName { get; set; }
    }
}