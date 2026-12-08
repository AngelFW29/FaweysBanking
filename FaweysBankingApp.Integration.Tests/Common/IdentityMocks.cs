using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace FaweysBankingApp.Integration.Tests.Common
{
    internal static class IdentityMocks
    {
        public static Mock<UserManager<AppUser>> CreateUserManager() => 
            new(new Mock<IUserStore<AppUser>>().Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }
}