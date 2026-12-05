namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class UserDetailDto : UserDto
    {
        public DateTime CreatedAt { get; set; }
        public MainAccountDto? MainAccount { get; set; }
    }
}