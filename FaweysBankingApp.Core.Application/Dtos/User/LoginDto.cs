using System.ComponentModel.DataAnnotations;

namespace FaweysBankingApp.Core.Application.Dtos.User
{
    public class LoginDto
    {
        public required string UserName { get; set; }
        public required string Password { get; set; }
    }
}