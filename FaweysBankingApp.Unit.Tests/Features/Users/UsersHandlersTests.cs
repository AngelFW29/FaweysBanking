using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Users.Commands;
using FaweysBankingApp.Core.Application.Features.Users.Queries;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;
using System.Linq.Expressions;
using static FaweysBankingApp.Core.Application.Features.Users.Queries.GetUsersQuery;

namespace FaweysBankingApp.Unit.Tests.Features.Users
{
    public class UsersHandlersTests
    {
        private readonly Mock<IUserService> _userService = new();
        private readonly Mock<IApiUserService> _apiUsers = new();
        private readonly Mock<ISavingsAccountRepository> _savingsAccounts = new();
        private readonly Mock<IGenericRepository<Commerce>> _commerces = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        public UsersHandlersTests()
        {
            _currentUser.Setup(c => c.UserId).Returns("admin-id");
        }

        #region GetUsersQuery

        [Fact]
        public async Task GetUsers_NoRole_SendsNullRoleAndPaging()
        {
            UserFilterDto? captured = null;
            var expected = new PagedResult<UserDto>();
            _userService
                .Setup(s => s.GetPagedAsync(It.IsAny<UserFilterDto>(), It.IsAny<CancellationToken>()))
                .Callback<UserFilterDto, CancellationToken>((filter, _) => captured = filter)
                .ReturnsAsync(expected);
            var handler = new GetUsersQueryHandler(_userService.Object);

            var result = await handler.Handle(new GetUsersQuery { Page = 2, PageSize = 10 }, CancellationToken.None);

            result.Should().BeSameAs(expected);
            captured.Should().NotBeNull();
            captured!.Role.Should().BeNull();
            captured.Page.Should().Be(2);
            captured.PageSize.Should().Be(10);
        }

        [Theory]
        [InlineData("administrador", Roles.Administrador)]
        [InlineData("Cajero", Roles.Cajero)]
        [InlineData("CLIENTE", Roles.Cliente)]
        public async Task GetUsers_RoleFilter_ParsesRoleIgnoringCase(string role, Roles expectedRole)
        {
            UserFilterDto? captured = null;
            _userService
                .Setup(s => s.GetPagedAsync(It.IsAny<UserFilterDto>(), It.IsAny<CancellationToken>()))
                .Callback<UserFilterDto, CancellationToken>((filter, _) => captured = filter)
                .ReturnsAsync(new PagedResult<UserDto>());
            var handler = new GetUsersQueryHandler(_userService.Object);

            await handler.Handle(new GetUsersQuery { Role = role }, CancellationToken.None);

            captured!.Role.Should().Be(expectedRole);
        }

        #endregion

        #region GetUserByIdQuery

        [Fact]
        public async Task GetUserById_UserWithPrimaryAccount_FillsMainAccount()
        {
            _apiUsers
                .Setup(u => u.GetDetailAsync("user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserDetailDto { Id = "user-1", UserName = "cliente01", Role = "Cliente" });
            _savingsAccounts
                .Setup(r => r.GetActivePrimaryByClientAsync("user-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SavingsAccount
                {
                    AccountNumber = "123456789",
                    ClientId = "user-1",
                    Balance = 17000m,
                    Type = AccountType.Primary,
                    Status = AccountStatus.Active
                });
            var handler = new GetUserByIdQueryHandler(_apiUsers.Object, _savingsAccounts.Object);

            var result = await handler.Handle(new GetUserByIdQuery("user-1"), CancellationToken.None);

            result.MainAccount.Should().NotBeNull();
            result.MainAccount!.AccountNumber.Should().Be("123456789");
            result.MainAccount.Balance.Should().Be(17000m);
            result.MainAccount.IsPrincipal.Should().BeTrue();
            result.MainAccount.Status.Should().Be("Activa");
        }

        [Fact]
        public async Task GetUserById_UserWithoutPrimaryAccount_LeavesMainAccountNull()
        {
            _apiUsers
                .Setup(u => u.GetDetailAsync("user-2", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UserDetailDto { Id = "user-2", UserName = "cajero01", Role = "Cajero" });
            _savingsAccounts
                .Setup(r => r.GetActivePrimaryByClientAsync("user-2", It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);
            var handler = new GetUserByIdQueryHandler(_apiUsers.Object, _savingsAccounts.Object);

            var result = await handler.Handle(new GetUserByIdQuery("user-2"), CancellationToken.None);

            result.MainAccount.Should().BeNull();
        }

        [Fact]
        public async Task GetUserById_UserDoesNotExist_ThrowsNotFoundWithoutQueryingAccounts()
        {
            _apiUsers
                .Setup(u => u.GetDetailAsync("missing", It.IsAny<CancellationToken>()))
                .ThrowsAsync(new NotFoundException("El usuario indicado no existe."));
            var handler = new GetUserByIdQueryHandler(_apiUsers.Object, _savingsAccounts.Object);

            Func<Task> act = () => handler.Handle(new GetUserByIdQuery("missing"), CancellationToken.None);

            await act.Should().ThrowAsync<NotFoundException>();
            _savingsAccounts.Verify(
                r => r.GetActivePrimaryByClientAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        #endregion

        #region GetCommerceUsersQuery

        private void SetupCommerces(params Commerce[] commerces)
        {
            IReadOnlyList<Commerce> list = commerces;
            _commerces
                .Setup(r => r.FindAsync(
                    It.IsAny<Expression<Func<Commerce, bool>>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<Expression<Func<Commerce, object>>[]>()))
                .ReturnsAsync(list);
        }

        private static Commerce NewCommerce(int id, string name, string userId) => new()
        {
            Id = id,
            Name = name,
            Email = $"{name}@tienda.com",
            PhoneNumber = "8095551234",
            Rnc = "101999999",
            CreatedByUserId = "admin-id",
            UserId = userId
        };

        [Fact]
        public async Task GetCommerceUsers_AttachesCommerceDataAndKeepsPaging()
        {
            _apiUsers
                .Setup(u => u.GetCommerceUsersPagedAsync(1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<UserDto>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data = new List<UserDto> { new() { Id = "user-1", UserName = "commerce01", Role = "Comercio" } }
                });
            SetupCommerces(NewCommerce(5, "Tienda Demo", "user-1"));
            var handler = new GetCommerceUsersQueryHandler(_apiUsers.Object, _commerces.Object);

            var result = await handler.Handle(new GetCommerceUsersQuery(), CancellationToken.None);

            result.Page.Should().Be(1);
            result.PageSize.Should().Be(20);
            result.TotalRecords.Should().Be(1);
            result.Data.Should().ContainSingle();
            result.Data[0].UserName.Should().Be("commerce01");
            result.Data[0].CommerceId.Should().Be(5);
            result.Data[0].CommerceName.Should().Be("Tienda Demo");
        }

        [Fact]
        public async Task GetCommerceUsers_UserWithoutCommerce_LeavesCommerceDataNull()
        {
            _apiUsers
                .Setup(u => u.GetCommerceUsersPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<UserDto>
                {
                    Data = new List<UserDto> { new() { Id = "user-9", UserName = "huerfano", Role = "Comercio" } }
                });
            SetupCommerces();
            var handler = new GetCommerceUsersQueryHandler(_apiUsers.Object, _commerces.Object);

            var result = await handler.Handle(new GetCommerceUsersQuery(), CancellationToken.None);

            result.Data[0].CommerceId.Should().BeNull();
            result.Data[0].CommerceName.Should().BeNull();
        }

        [Fact]
        public async Task GetCommerceUsers_EmptyPage_DoesNotQueryCommerces()
        {
            _apiUsers
                .Setup(u => u.GetCommerceUsersPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<UserDto>());
            var handler = new GetCommerceUsersQueryHandler(_apiUsers.Object, _commerces.Object);

            var result = await handler.Handle(new GetCommerceUsersQuery(), CancellationToken.None);

            result.Data.Should().BeEmpty();
            _commerces.Verify(
                r => r.FindAsync(
                    It.IsAny<Expression<Func<Commerce, bool>>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<Expression<Func<Commerce, object>>[]>()),
                Times.Never);
        }

        #endregion

        #region CreateUserCommand
        private static CreateUserCommand NewCreateUserCommand(string role) => new()
        {
            FirstName = "María",
            LastName = "Gómez",
            Identification = "00187654321",
            Email = "cliente01@artemis.com",
            UserName = "cliente01",
            Password = "123P@$$word!",
            ConfirmPassword = "123P@$$word!",
            Role = role,
            InitialAmount = 5000m
        };

        [Fact]
        public async Task CreateUser_ValidCommand_SendsMappedDataAndResponsibleUser()
        {
            CreateUserDto? captured = null;
            string? capturedBy = null;
            _apiUsers
                .Setup(s => s.CreateAsync(It.IsAny<CreateUserDto>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Callback<CreateUserDto, string?, CancellationToken>((dto, by, _) =>
                {
                    captured = dto;
                    capturedBy = by;
                })
                .ReturnsAsync(new UserCreatedDto { Id = "new-id" });
            var handler = new CreateUserCommandHandler(_apiUsers.Object, _currentUser.Object);

            var result = await handler.Handle(NewCreateUserCommand("Cliente"), CancellationToken.None);

            result.Id.Should().Be("new-id");
            captured.Should().NotBeNull();
            captured!.FirstName.Should().Be("María");
            captured.IdCard.Should().Be("00187654321");
            captured.Email.Should().Be("cliente01@artemis.com");
            captured.UserName.Should().Be("cliente01");
            captured.Password.Should().Be("123P@$$word!");
            captured.Role.Should().Be(Roles.Cliente);
            captured.InitialAmount.Should().Be(5000m);
            capturedBy.Should().Be("admin-id");
        }

        [Theory]
        [InlineData("cliente", Roles.Cliente)]
        [InlineData("ADMINISTRADOR", Roles.Administrador)]
        public async Task CreateUser_Role_IsParsedIgnoringCase(string role, Roles expectedRole)
        {
            CreateUserDto? captured = null;
            _apiUsers
                .Setup(s => s.CreateAsync(It.IsAny<CreateUserDto>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Callback<CreateUserDto, string?, CancellationToken>((dto, _, _) => captured = dto)
                .ReturnsAsync(new UserCreatedDto());
            var handler = new CreateUserCommandHandler(_apiUsers.Object, _currentUser.Object);

            await handler.Handle(NewCreateUserCommand(role), CancellationToken.None);

            captured!.Role.Should().Be(expectedRole);
        }

        #endregion

        #region CreateCommerceUserCommand

        [Fact]
        public async Task CreateCommerceUser_ValidCommand_UsesCommerceRoleAndRouteCommerceId()
        {
            int capturedCommerceId = 0;
            CreateUserDto? captured = null;
            _apiUsers
                .Setup(s => s.CreateCommerceUserAsync(
                    It.IsAny<int>(), It.IsAny<CreateUserDto>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Callback<int, CreateUserDto, string?, CancellationToken>((commerceId, dto, _, _) =>
                {
                    capturedCommerceId = commerceId;
                    captured = dto;
                })
                .ReturnsAsync(new CommerceUserCreatedDto { Id = "new-id", CommerceId = 5 });
            var handler = new CreateCommerceUserCommandHandler(_apiUsers.Object, _currentUser.Object);

            var result = await handler.Handle(
                new CreateCommerceUserCommand
                {
                    CommerceId = 5,
                    FirstName = "Usuario",
                    LastName = "Comercio",
                    Identification = "10199999999",
                    Email = "commerce02@artemis.com",
                    UserName = "commerce02",
                    Password = "123P@$$word!",
                    ConfirmPassword = "123P@$$word!",
                    InitialAmount = 100m
                },
                CancellationToken.None);

            result.CommerceId.Should().Be(5);
            capturedCommerceId.Should().Be(5);
            captured!.Role.Should().Be(Roles.Comercio);
            captured.IdCard.Should().Be("10199999999");
            captured.InitialAmount.Should().Be(100m);
        }

        #endregion

        #region UpdateUserCommand

        private (UpdateUserCommandHandler Handler, Func<EditUserDto?> Captured, Func<string?> CapturedBy)
            NewUpdateHandler()
        {
            EditUserDto? captured = null;
            string? capturedBy = null;
            _apiUsers
                .Setup(s => s.UpdateAsync(It.IsAny<EditUserDto>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .Callback<EditUserDto, string?, CancellationToken>((dto, by, _) =>
                {
                    captured = dto;
                    capturedBy = by;
                })
                .Returns(Task.CompletedTask);

            return (new UpdateUserCommandHandler(_apiUsers.Object, _currentUser.Object), () => captured, () => capturedBy);
        }

        private static UpdateUserCommand NewUpdateCommand(string? password) => new()
        {
            Id = "user-1",
            FirstName = "María",
            LastName = "Gómez",
            Identification = "00187654321",
            Email = "maria.gomez@artemis.com",
            UserName = "cliente01",
            Password = password,
            ConfirmPassword = password,
            AdditionalAmount = 12000m
        };

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task UpdateUser_EmptyPassword_SendsNullSoItIsNotChanged(string? password)
        {
            var (handler, captured, _) = NewUpdateHandler();

            await handler.Handle(NewUpdateCommand(password), CancellationToken.None);

            captured()!.Password.Should().BeNull();
        }

        [Fact]
        public async Task UpdateUser_WithPassword_SendsAllDataAndResponsibleUser()
        {
            var (handler, captured, capturedBy) = NewUpdateHandler();

            await handler.Handle(NewUpdateCommand("Nueva123!"), CancellationToken.None);

            var dto = captured()!;
            dto.Id.Should().Be("user-1");
            dto.IdCard.Should().Be("00187654321");
            dto.UserName.Should().Be("cliente01");
            dto.Password.Should().Be("Nueva123!");
            dto.AdditionalAmount.Should().Be(12000m);
            capturedBy().Should().Be("admin-id");
        }

        #endregion

        #region ChangeUserStatusCommand

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ChangeUserStatus_SendsIdStatusAndCurrentUser(bool status)
        {
            _apiUsers
                .Setup(s => s.SetStatusAsync("user-1", status, "admin-id", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var handler = new ChangeUserStatusCommandHandler(_apiUsers.Object, _currentUser.Object);

            await handler.Handle(new ChangeUserStatusCommand { Id = "user-1", Status = status }, CancellationToken.None);

            _apiUsers.Verify(
                s => s.SetStatusAsync("user-1", status, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }

        #endregion
    }
}