using System.Linq.Expressions;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Unit.Tests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public class UserServiceForWebApiTests : IDisposable
    {
        private readonly IdentityTestHost _host = new();
        private readonly Mock<ISavingsService> _savings = new();
        private readonly Mock<IUserTokenService> _tokens = new();
        private readonly Mock<IEmailService> _email = new();
        private readonly Mock<IGenericRepository<Commerce>> _commerces = new();
        private readonly Mock<IUnitOfWork> _unitOfWork = new();
        private readonly UserServiceForWebApi _service;

        public UserServiceForWebApiTests()
        {
            _tokens
                .Setup(t => t.CreateAsync(
                    It.IsAny<string>(), TokenType.Activation, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("activation-token");
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _service = new UserServiceForWebApi(
                _host.Context,
                _host.UserManager,
                _savings.Object,
                _tokens.Object,
                _email.Object,
                _commerces.Object,
                _unitOfWork.Object,
                NullLogger<UserServiceForWebApi>.Instance);
        }
        public void Dispose() => _host.Dispose();

        #region CreateAsync

        [Fact]
        public async Task CreateAsync_CommerceRole_ThrowsBusinessException()
        {
            Func<Task> act = () => _service.CreateAsync(NewCreateDto(role: Roles.Comercio), "admin-id");

            await act.Should().ThrowAsync<BusinessException>().WithMessage(InvalidRole);
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_DuplicatedData_ThrowsConflictWithAllMessages()
        {
            await _host.CreateUserAsync("existente", Roles.Cliente);

            Func<Task> act = () => _service.CreateAsync(NewCreateDto("existente"), "admin-id");

            var exception = await act.Should().ThrowAsync<ConflictException>();
            exception.Which.Message.Should()
                .Contain(DuplicateIdCard).And.Contain(DuplicateEmail).And.Contain(DuplicateUserName);
            VerifyNoPrimaryAccountCreated();
        }

        [Fact]
        public async Task CreateAsync_WeakPassword_ThrowsBusinessExceptionWithSpanishMessage()
        {
            var dto = NewCreateDto();
            dto.Password = "abc";

            Func<Task> act = () => _service.CreateAsync(dto, "admin-id");

            var exception = await act.Should().ThrowAsync<BusinessException>();
            exception.Which.Message.Should().Contain("8 caracteres");
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_Client_ReturnsInactiveUserCreatesTheAccountAndEmailsTheTokenWithoutALink()
        {
            string? body = null;
            _email
                .Setup(e => e.SendAsync(
                    "nuevo@prueba.com", "Token de activación de cuenta", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, emailBody, _) => body = emailBody)
                .ReturnsAsync(true);

            var result = await _service.CreateAsync(NewCreateDto(), "admin-id");

            var user = (await FindAsync("nuevo"))!;
            result.Id.Should().Be(user.Id);
            result.UserName.Should().Be("nuevo");
            result.Email.Should().Be("nuevo@prueba.com");
            result.Role.Should().Be("Cliente");
            result.IsActive.Should().BeFalse();
            _savings.Verify(
                s => s.CreatePrimaryAccountAsync(user.Id, 5000m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
            body.Should().Contain("activation-token").And.NotContain("href");
        }

        [Fact]
        public async Task CreateAsync_ClientWithoutInitialAmount_CreatesTheAccountWithZero()
        {
            await _service.CreateAsync(NewCreateDto(amount: null), "admin-id");

            var user = (await FindAsync("nuevo"))!;
            _savings.Verify(
                s => s.CreatePrimaryAccountAsync(user.Id, 0m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(Roles.Administrador)]
        [InlineData(Roles.Cajero)]
        public async Task CreateAsync_AdministratorOrCashier_DoesNotCreateAnAccount(Roles role)
        {
            var result = await _service.CreateAsync(NewCreateDto(role: role), "admin-id");

            result.Role.Should().Be(role.ToString());
            VerifyNoPrimaryAccountCreated();
        }

        [Fact]
        public async Task CreateAsync_PrimaryAccountFails_DeletesTheUserAndRethrows()
        {
            SetupPrimaryAccountFailure();

            Func<Task> act = () => _service.CreateAsync(NewCreateDto(), "admin-id");

            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("fallo de cuenta");
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_TokenEmailFails_StillReturnsTheCreatedUser()
        {
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var result = await _service.CreateAsync(NewCreateDto(), "admin-id");

            result.Id.Should().NotBeNullOrEmpty();
            (await FindAsync("nuevo")).Should().NotBeNull();
        }
        #endregion

        #region CreateCommerceUserAsync

        [Fact]
        public async Task CreateCommerceUserAsync_CommerceDoesNotExist_ThrowsNotFoundAndCreatesNothing()
        {
            SetupCommerce(99, null);

            Func<Task> act = () => _service.CreateCommerceUserAsync(99, NewCreateDto(role: Roles.Comercio), "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(CommerceNotFound);
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateCommerceUserAsync_CommerceAlreadyHasUser_ThrowsConflict()
        {
            SetupCommerce(5, NewCommerce(userId: "otro-usuario"));

            Func<Task> act = () => _service.CreateCommerceUserAsync(5, NewCreateDto(role: Roles.Comercio), "admin-id");

            await act.Should().ThrowAsync<ConflictException>().WithMessage(CommerceHasUser);
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateCommerceUserAsync_DuplicatedData_ThrowsConflictWithoutLinkingTheCommerce()
        {
            var commerce = NewCommerce();
            SetupCommerce(5, commerce);
            await _host.CreateUserAsync("existente", Roles.Cliente);

            Func<Task> act = () => _service.CreateCommerceUserAsync(5, NewCreateDto("existente", Roles.Comercio), "admin-id");

            await act.Should().ThrowAsync<ConflictException>();
            commerce.UserId.Should().BeNull();
            _commerces.Verify(
                r => r.UpdateAsync(It.IsAny<Commerce>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateCommerceUserAsync_Valid_CreatesInactiveCommerceUserLinksItAndCreatesItsAccount()
        {
            var commerce = NewCommerce();
            SetupCommerce(5, commerce);

            var result = await _service.CreateCommerceUserAsync(
                5, NewCreateDto("comercio2", Roles.Comercio, 100m), "admin-id");

            var user = (await FindAsync("comercio2"))!;
            result.Id.Should().Be(user.Id);
            result.CommerceId.Should().Be(5);
            result.Role.Should().Be("Comercio");
            result.IsActive.Should().BeFalse();
            (await _host.UserManager.IsInRoleAsync(user, "Comercio")).Should().BeTrue();
            commerce.UserId.Should().Be(user.Id);
            _commerces.Verify(r => r.UpdateAsync(commerce, It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Once);
            _savings.Verify(
                s => s.CreatePrimaryAccountAsync(user.Id, 100m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
            _email.Verify(
                e => e.SendAsync(user.Email!, "Token de activación de cuenta", It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateCommerceUserAsync_PrimaryAccountFails_UnlinksTheCommerceDeletesTheUserAndRethrows()
        {
            var commerce = NewCommerce();
            SetupCommerce(5, commerce);
            SetupPrimaryAccountFailure();

            Func<Task> act = () => _service.CreateCommerceUserAsync(
                5, NewCreateDto("comercio2", Roles.Comercio, 100m), "admin-id");

            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("fallo de cuenta");
            commerce.UserId.Should().BeNull();
            (await FindAsync("comercio2")).Should().BeNull();
            _unitOfWork.Verify(u => u.SaveChangesAsync(), Times.Exactly(2));
        }
        #endregion

        #region UpdateAsync

        [Fact]
        public async Task UpdateAsync_UnknownUser_ThrowsNotFound()
        {
            Func<Task> act = () => _service.UpdateAsync(new EditUserDto { Id = "no-existe" }, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task UpdateAsync_DataOfAnotherUser_ThrowsConflict()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            await _host.CreateUserAsync("cliente2", Roles.Cliente);
            var dto = NewEditDto(user, d => d.Email = "cliente2@prueba.com");

            Func<Task> act = () => _service.UpdateAsync(dto, "admin-id");

            var exception = await act.Should().ThrowAsync<ConflictException>();
            exception.Which.Message.Should().Contain("Ya existe otro usuario registrado con este correo electrónico.");
        }

        [Fact]
        public async Task UpdateAsync_AdministratorEditingItself_IsAllowed()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            await _service.UpdateAsync(NewEditDto(admin, d => d.FirstName = "Renombrado"), admin.Id);

            (await _host.ReloadAsync(admin.Id))!.FirstName.Should().Be("Renombrado");
        }

        [Fact]
        public async Task UpdateAsync_WeakPassword_ThrowsBusinessException()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            Func<Task> act = () => _service.UpdateAsync(NewEditDto(user, d => d.Password = "abc"), "admin-id");

            var exception = await act.Should().ThrowAsync<BusinessException>();
            exception.Which.Message.Should().Contain("8 caracteres");
        }

        [Fact]
        public async Task UpdateAsync_WithoutPassword_KeepsTheCurrentPassword()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            await _service.UpdateAsync(NewEditDto(user, d => d.FirstName = "María"), "admin-id");

            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.FirstName.Should().Be("María");
            (await _host.UserManager.CheckPasswordAsync(reloaded, IdentityTestHost.DefaultPassword)).Should().BeTrue();
        }

        [Theory]
        [InlineData(Roles.Cliente)]
        [InlineData(Roles.Comercio)]
        public async Task UpdateAsync_AdditionalAmountForClientOrCommerce_IsAddedToThePrimaryAccount(Roles role)
        {
            var user = await _host.CreateUserAsync("usuario1", role);

            await _service.UpdateAsync(NewEditDto(user, d => d.AdditionalAmount = 500m), "admin-id");

            _savings.Verify(
                s => s.AddToPrimaryAccountAsync(user.Id, 500m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_AdditionalAmountForAdministrator_IsIgnored()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            await _service.UpdateAsync(NewEditDto(admin, d => d.AdditionalAmount = 500m), "admin-id");

            VerifyNoAdditionalAmount();
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        public async Task UpdateAsync_ZeroOrMissingAdditionalAmount_DoesNotTouchTheBalance(int? amount)
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            await _service.UpdateAsync(NewEditDto(user, d => d.AdditionalAmount = amount), "admin-id");

            VerifyNoAdditionalAmount();
        }
        #endregion

        #region SetStatusAsync

        [Fact]
        public async Task SetStatusAsync_UnknownUser_ThrowsNotFound()
        {
            Func<Task> act = () => _service.SetStatusAsync("no-existe", false, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task SetStatusAsync_OwnAccount_ThrowsForbiddenAndKeepsTheStatus()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            Func<Task> act = () => _service.SetStatusAsync(admin.Id, false, admin.Id);

            await act.Should().ThrowAsync<ForbiddenException>().WithMessage(OwnStatus);
            (await _host.ReloadAsync(admin.Id))!.IsActive.Should().BeTrue();
        }

        [Theory]
        [InlineData(Roles.Cliente, true, false)]
        [InlineData(Roles.Cliente, false, true)]
        [InlineData(Roles.Comercio, true, false)]
        public async Task SetStatusAsync_AnotherUser_ChangesTheStatus(Roles role, bool initialStatus, bool newStatus)
        {
            var user = await _host.CreateUserAsync("usuario1", role, isActive: initialStatus);

            await _service.SetStatusAsync(user.Id, newStatus, "admin-id");

            (await _host.ReloadAsync(user.Id))!.IsActive.Should().Be(newStatus);
            VerifyNoPrimaryAccountCreated();
            VerifyNoAdditionalAmount();
        }
        #endregion

        #region Test Data Helpers & const messages

        private static CreateUserDto NewCreateDto(
            string userName = "nuevo", Roles role = Roles.Cliente, decimal? amount = 5000m) => new()
            {
                FirstName = "Nuevo",
                LastName = "Usuario",
                IdCard = $"cedula-{userName}",
                Email = $"{userName}@prueba.com",
                UserName = userName,
                Password = IdentityTestHost.DefaultPassword,
                Role = role,
                InitialAmount = amount
            };

        private static EditUserDto NewEditDto(AppUser user, Action<EditUserDto>? change = null)
        {
            var dto = new EditUserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                IdCard = user.IdCard!,
                Email = user.Email!,
                UserName = user.UserName!
            };
            change?.Invoke(dto);
            return dto;
        }

        private static Commerce NewCommerce(int id = 5, string? userId = null) => new()
        {
            Id = id,
            Name = "Tienda Demo",
            Email = "contacto@tiendademo.com",
            PhoneNumber = "8095551234",
            Rnc = "101999999",
            CreatedByUserId = "admin-id",
            UserId = userId
        };

        private void SetupCommerce(int id, Commerce? commerce) =>
            _commerces
                .Setup(r => r.GetByIdAsync(
                    id, It.IsAny<CancellationToken>(), It.IsAny<Expression<Func<Commerce, object>>[]>()))
                .ReturnsAsync(commerce);

        private Task<AppUser?> FindAsync(string userName) => _host.UserManager.FindByNameAsync(userName);

        private void SetupPrimaryAccountFailure() =>
            _savings
                .Setup(s => s.CreatePrimaryAccountAsync(
                    It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("fallo de cuenta"));

        private void VerifyNoPrimaryAccountCreated() =>
            _savings.Verify(
                s => s.CreatePrimaryAccountAsync(
                    It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
                Times.Never);

        private void VerifyNoAdditionalAmount() =>
            _savings.Verify(
                s => s.AddToPrimaryAccountAsync(
                    It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()),
                Times.Never);

        // Const messages
        private const string DuplicateIdCard = "Ya existe un usuario registrado con esta cédula.";
        private const string DuplicateEmail = "Ya existe un usuario registrado con este correo electrónico.";
        private const string DuplicateUserName = "Ya existe un usuario registrado con este nombre de usuario.";
        private const string InvalidRole = "El campo role solo puede tener los valores Administrador, Cajero o Cliente.";
        private const string CommerceNotFound = "El comercio indicado no existe.";
        private const string CommerceHasUser = "El comercio ya tiene un usuario asociado.";
        private const string UserNotFound = "El usuario indicado no existe.";
        private const string OwnStatus = "No puede modificar el estado de su propia cuenta.";
        #endregion
    }
}