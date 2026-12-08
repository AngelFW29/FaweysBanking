using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using FaweysBankingApp.Integration.Tests.Common;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace FaweysBankingApp.Integration.Tests.Services
{
    public class UserQueriesTests
    {
        private readonly string _databaseName = TestDatabases.NewName();
        private IdentityContext NewContext() => TestDatabases.CreateIdentityContext(_databaseName);

        #region UserService.GetPagedAsync 

        [Fact]
        public async Task GetPagedAsync_AllUsers_ExcludesCommerceUsersAndOrdersNewestFirst()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context).GetPagedAsync(new UserFilterDto());

            result.TotalRecords.Should().Be(4);
            result.Data.Select(u => u.UserName).Should().Equal("cliente2", "cliente1", "cajero", "admin");
            result.Data.Should().NotContain(u => u.Role == "Comercio");
        }

        [Fact]
        public async Task GetPagedAsync_RoleFilter_ReturnsOnlyThatRole()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context)
                .GetPagedAsync(new UserFilterDto { Role = Roles.Cliente });

            result.TotalRecords.Should().Be(2);
            result.Data.Should().OnlyContain(u => u.Role == "Cliente");
        }

        [Fact]
        public async Task GetPagedAsync_CommerceRoleFilter_StillReturnsNoCommerceUsers()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context)
                .GetPagedAsync(new UserFilterDto { Role = Roles.Comercio });

            result.Data.Should().BeEmpty();
        }

        [Fact]
        public async Task GetPagedAsync_SecondPage_ReturnsRemainingUsersAndTotals()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context)
                .GetPagedAsync(new UserFilterDto { Page = 2, PageSize = 2 });

            result.Data.Select(u => u.UserName).Should().Equal("cajero", "admin");
            result.TotalPages.Should().Be(2);
        }

        [Fact]
        public async Task GetPagedAsync_PageSizeAboveTheMaximum_IsLimitedToTwenty()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context)
                .GetPagedAsync(new UserFilterDto { PageSize = 100 });

            result.PageSize.Should().Be(20);
        }

        [Fact]
        public async Task GetPagedAsync_PageBelowOne_IsTreatedAsFirstPage()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context)
                .GetPagedAsync(new UserFilterDto { Page = 0 });

            result.Page.Should().Be(1);
            result.Data.Should().NotBeEmpty();
        }

        [Fact]
        public async Task GetPagedAsync_ExposesStatusAndIdCard()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewWebUserService(context).GetPagedAsync(new UserFilterDto());

            var inactive = result.Data.Single(u => u.UserName == "cliente2");
            inactive.IsActive.Should().BeFalse();
            inactive.IdCard.Should().Be("cedula-u4");
        }
        #endregion

        #region UserServiceForWebApi

        [Fact]
        public async Task GetCommerceUsersPagedAsync_ReturnsOnlyCommerceUsers()
        {
            await SeedStandardUsersAsync();
            await using var context = NewContext();

            var result = await NewApiUserService(context).GetCommerceUsersPagedAsync(1, 20);

            result.TotalRecords.Should().Be(1);
            result.Data.Single().UserName.Should().Be("commerce01");
            result.Data.Single().Role.Should().Be("Comercio");
        }

        [Fact]
        public async Task GetDetailAsync_ExistingUser_ReturnsDataAndCreationDate()
        {
            var createdAt = DateTime.UtcNow.AddDays(-3);
            await SeedUserAsync("u3", "cliente1", Roles.Cliente, createdAt);
            await using var context = NewContext();

            var result = await NewApiUserService(context).GetDetailAsync("u3");

            result.UserName.Should().Be("cliente1");
            result.Role.Should().Be("Cliente");
            result.CreatedAt.Should().BeCloseTo(createdAt, TimeSpan.FromSeconds(1));
            result.MainAccount.Should().BeNull();
        }

        [Fact]
        public async Task GetDetailAsync_CommerceUser_IsAlsoReturned()
        {
            await SeedUserAsync("u5", "commerce01", Roles.Comercio, DateTime.UtcNow);
            await using var context = NewContext();

            var result = await NewApiUserService(context).GetDetailAsync("u5");

            result.Role.Should().Be("Comercio");
        }

        [Fact]
        public async Task GetDetailAsync_UnknownUser_ThrowsNotFound()
        {
            await using var context = NewContext();

            Func<Task> act = () => NewApiUserService(context).GetDetailAsync("no-existe");

            await act.Should().ThrowAsync<NotFoundException>()
                .WithMessage("El usuario indicado no existe.");
        }
        #endregion

        #region Test Data Helpers
        private async Task SeedUserAsync(string id, string userName, Roles role, DateTime createdAt, bool isActive = true)
        {
            var roleName = role.ToString();
            await using var context = NewContext();

            var roleEntity = await context.Roles.FirstOrDefaultAsync(r => r.Name == roleName)
                ?? context.Roles.Add(new IdentityRole
                {
                    Id = $"role-{roleName}",
                    Name = roleName,
                    NormalizedName = roleName.ToUpperInvariant()
                }).Entity;

            context.Users.Add(new AppUser
            {
                Id = id,
                UserName = userName,
                FirstName = userName,
                LastName = "Prueba",
                IdCard = $"cedula-{id}",
                Email = $"{userName}@prueba.com",
                IsActive = isActive,
                CreatedAt = createdAt
            });
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = id, RoleId = roleEntity.Id });

            await context.SaveChangesAsync();
        }
        private async Task SeedStandardUsersAsync()
        {
            var now = DateTime.UtcNow;
            await SeedUserAsync("u1", "admin", Roles.Administrador, now.AddDays(-5));
            await SeedUserAsync("u2", "cajero", Roles.Cajero, now.AddDays(-4));
            await SeedUserAsync("u3", "cliente1", Roles.Cliente, now.AddDays(-3));
            await SeedUserAsync("u4", "cliente2", Roles.Cliente, now.AddDays(-2), isActive: false);
            await SeedUserAsync("u5", "commerce01", Roles.Comercio, now.AddDays(-1));
        }
        private static UserService NewWebUserService(IdentityContext context) => new(
            context,
            IdentityMocks.CreateUserManager().Object,
            Mock.Of<ISavingsService>(),
            Mock.Of<IUserTokenService>(),
            Mock.Of<IEmailService>(),
            Options.Create(new AppLinksSettings()),
            NullLogger<UserService>.Instance);
        private static UserServiceForWebApi NewApiUserService(IdentityContext context) => new(
            context,
            IdentityMocks.CreateUserManager().Object,
            Mock.Of<ISavingsService>(),
            Mock.Of<IUserTokenService>(),
            Mock.Of<IEmailService>(),
            Mock.Of<IGenericRepository<Commerce>>(),
            Mock.Of<IUnitOfWork>(),
            NullLogger<UserServiceForWebApi>.Instance);
        #endregion
    }
}