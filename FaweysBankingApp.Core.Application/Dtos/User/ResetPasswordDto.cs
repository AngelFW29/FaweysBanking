namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class ResetPasswordDto
    {
        public required string Token { get; set; }
        public required string Password { get; set; }
        public string? UserId { get; set; }
    }
}