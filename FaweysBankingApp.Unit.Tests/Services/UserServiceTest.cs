using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using FaweysBankingApp.Unit.Tests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public class UserServiceTests : IDisposable
    {
        private readonly IdentityTestHost _host = new();
        private readonly Mock<ISavingsService> _savings = new();
        private readonly Mock<IUserTokenService> _tokens = new();
        private readonly Mock<IEmailService> _email = new();
        private readonly UserService _service;

        public UserServiceTests()
        {
            _tokens
                .Setup(t => t.CreateAsync(
                    It.IsAny<string>(), TokenType.Activation, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("activation-token");
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            _service = new UserService(
                _host.Context,
                _host.UserManager,
                _savings.Object,
                _tokens.Object,
                _email.Object,
                Options.Create(new AppLinksSettings { ActivationUrl = "https://localhost/Account/Activate" }),
                NullLogger<UserService>.Instance);
        }

        public void Dispose() => _host.Dispose();

        #region CreateAsync: validation 

        [Fact]
        public async Task CreateAsync_DuplicatedIdCardEmailAndUserName_ReportsAllThreeAndCreatesNothing()
        {
            await _host.CreateUserAsync("existente", Roles.Cliente);

            var result = await _service.CreateAsync(NewCreateDto("existente"), "admin-id");

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().BeEquivalentTo(DuplicateIdCard, DuplicateEmail, DuplicateUserName);
            VerifyNoPrimaryAccountCreated();
            VerifyNoEmailSent();
        }

        [Fact]
        public async Task CreateAsync_OnlyIdCardDuplicated_ReportsOnlyThatError()
        {
            await _host.CreateUserAsync("existente");
            var dto = NewCreateDto("otro");
            dto.IdCard = "cedula-existente";

            var result = await _service.CreateAsync(dto, "admin-id");

            result.Errors.Should().Equal(DuplicateIdCard);
            (await FindAsync("otro")).Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_OnlyEmailDuplicated_ReportsOnlyThatError()
        {
            await _host.CreateUserAsync("existente");
            var dto = NewCreateDto("otro");
            dto.Email = "existente@prueba.com";

            var result = await _service.CreateAsync(dto, "admin-id");

            result.Errors.Should().Equal(DuplicateEmail);
        }

        [Fact]
        public async Task CreateAsync_OnlyUserNameDuplicated_ReportsOnlyThatError()
        {
            await _host.CreateUserAsync("existente");
            var dto = NewCreateDto("otro");
            dto.UserName = "existente";

            var result = await _service.CreateAsync(dto, "admin-id");

            result.Errors.Should().Equal(DuplicateUserName);
        }

        [Fact]
        public async Task CreateAsync_CommerceRole_IsRejected()
        {
            var result = await _service.CreateAsync(NewCreateDto(role: Roles.Comercio), "admin-id");

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().Equal(InvalidRole);
            (await FindAsync("nuevo")).Should().BeNull();
        }

        [Fact]
        public async Task CreateAsync_NegativeInitialAmountForClient_IsRejected()
        {
            var result = await _service.CreateAsync(NewCreateDto(amount: -5m), "admin-id");

            result.Errors.Should().Equal(NegativeAmount);
            (await FindAsync("nuevo")).Should().BeNull();
            VerifyNoPrimaryAccountCreated();
        }

        [Fact]
        public async Task CreateAsync_WeakPassword_FailsWithSpanishMessageAndCreatesNothing()
        {
            var dto = NewCreateDto();
            dto.Password = "abc";

            var result = await _service.CreateAsync(dto, "admin-id");

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().Contain(error => error.Contains("8 caracteres"));
            (await FindAsync("nuevo")).Should().BeNull();
            VerifyNoPrimaryAccountCreated();
            VerifyNoEmailSent();
        }
        #endregion

        #region CreateAsync: success 

        [Fact]
        public async Task CreateAsync_Client_CreatesInactiveUserWithPrimaryAccountAndActivationEmail()
        {
            string? body = null;
            _email
                .Setup(e => e.SendAsync(
                    "nuevo@prueba.com", "Activación de cuenta", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, emailBody, _) => body = emailBody)
                .ReturnsAsync(true);

            var result = await _service.CreateAsync(NewCreateDto(), "admin-id");

            result.Succeeded.Should().BeTrue();
            result.Warning.Should().BeNull();
            var user = (await FindAsync("nuevo"))!;
            user.IsActive.Should().BeFalse();
            (await _host.UserManager.IsInRoleAsync(user, "Cliente")).Should().BeTrue();
            _savings.Verify(
                s => s.CreatePrimaryAccountAsync(user.Id, 5000m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
            body.Should().Contain("https://localhost/Account/Activate?token=activation-token");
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
        public async Task CreateAsync_AdministratorOrCashier_CreatesInactiveUserWithoutAccount(Roles role)
        {
            var result = await _service.CreateAsync(NewCreateDto(role: role), "admin-id");

            result.Succeeded.Should().BeTrue();
            var user = (await FindAsync("nuevo"))!;
            user.IsActive.Should().BeFalse();
            (await _host.UserManager.IsInRoleAsync(user, role.ToString())).Should().BeTrue();
            VerifyNoPrimaryAccountCreated();
        }
        #endregion

        #region CreateAsync: failures after the user was saved

        [Fact]
        public async Task CreateAsync_PrimaryAccountFails_DeletesTheUserAndRethrows()
        {
            _savings
                .Setup(s => s.CreatePrimaryAccountAsync(
                    It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("fallo de cuenta"));

            Func<Task> act = () => _service.CreateAsync(NewCreateDto(), "admin-id");

            await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("fallo de cuenta");
            (await FindAsync("nuevo")).Should().BeNull();
            VerifyNoEmailSent();
        }

        [Fact]
        public async Task CreateAsync_ActivationEmailFails_KeepsTheUserAndReturnsTheWarning()
        {
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var result = await _service.CreateAsync(NewCreateDto(), "admin-id");

            result.Succeeded.Should().BeTrue();
            result.Warning.Should().Be(ActivationEmailFailed);
            (await FindAsync("nuevo")).Should().NotBeNull();
        }
        #endregion

        #region GetForEditAsync / GetForStatusChangeAsync

        [Fact]
        public async Task GetForEditAsync_OwnAccount_ThrowsBusinessException()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            Func<Task> act = () => _service.GetForEditAsync(admin.Id, admin.Id);

            await act.Should().ThrowAsync<BusinessException>().WithMessage(OwnEdit);
        }

        [Fact]
        public async Task GetForEditAsync_UnknownUser_ThrowsNotFound()
        {
            Func<Task> act = () => _service.GetForEditAsync("no-existe", "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task GetForEditAsync_CommerceUser_IsNotManageableFromTheWebApp()
        {
            var commerce = await _host.CreateUserAsync("comercio1", Roles.Comercio);

            Func<Task> act = () => _service.GetForEditAsync(commerce.Id, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task GetForEditAsync_ExistingUser_ReturnsItsDataAndRole()
        {
            var client = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            var result = await _service.GetForEditAsync(client.Id, "admin-id");

            result.UserName.Should().Be("cliente1");
            result.IdCard.Should().Be("cedula-cliente1");
            result.Role.Should().Be("Cliente");
        }

        [Fact]
        public async Task GetForStatusChangeAsync_OwnAccount_ThrowsBusinessException()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            Func<Task> act = () => _service.GetForStatusChangeAsync(admin.Id, admin.Id);

            await act.Should().ThrowAsync<BusinessException>().WithMessage(OwnStatus);
        }
        #endregion

        #region UpdateAsync

        [Fact]
        public async Task UpdateAsync_OwnAccount_ThrowsBusinessException()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            Func<Task> act = () => _service.UpdateAsync(NewEditDto(admin), admin.Id);

            await act.Should().ThrowAsync<BusinessException>().WithMessage(OwnEdit);
        }

        [Fact]
        public async Task UpdateAsync_UnknownUser_ThrowsNotFound()
        {
            var dto = new EditUserDto { Id = "no-existe" };

            Func<Task> act = () => _service.UpdateAsync(dto, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task UpdateAsync_CommerceUser_ThrowsNotFound()
        {
            var commerce = await _host.CreateUserAsync("comercio1", Roles.Comercio);

            Func<Task> act = () => _service.UpdateAsync(NewEditDto(commerce), "admin-id");

            await act.Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task UpdateAsync_DataOfAnotherUser_ReportsTheThreeConflicts()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            await _host.CreateUserAsync("cliente2", Roles.Cliente);
            var dto = NewEditDto(user, d =>
            {
                d.IdCard = "cedula-cliente2";
                d.Email = "cliente2@prueba.com";
                d.UserName = "cliente2";
            });

            var result = await _service.UpdateAsync(dto, "admin-id");

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().BeEquivalentTo(OtherIdCard, OtherEmail, OtherUserName);
            (await _host.ReloadAsync(user.Id))!.UserName.Should().Be("cliente1");
        }

        [Fact]
        public async Task UpdateAsync_ItsOwnUnchangedData_IsNotAConflict()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            var result = await _service.UpdateAsync(NewEditDto(user), "admin-id");

            result.Succeeded.Should().BeTrue();
        }

        [Fact]
        public async Task UpdateAsync_NegativeAdditionalAmount_IsRejectedAndNothingIsChanged()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            var dto = NewEditDto(user, d =>
            {
                d.FirstName = "Cambiado";
                d.AdditionalAmount = -5m;
            });

            var result = await _service.UpdateAsync(dto, "admin-id");

            result.Errors.Should().Equal(NegativeAdditional);
            (await _host.ReloadAsync(user.Id))!.FirstName.Should().Be("cliente1");
            VerifyNoAdditionalAmount();
        }

        [Fact]
        public async Task UpdateAsync_WithoutPassword_UpdatesTheFieldsAndKeepsThePassword()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            var dto = NewEditDto(user, d =>
            {
                d.FirstName = "María";
                d.LastName = "Gómez";
                d.IdCard = "nueva-cedula";
                d.Email = "maria@prueba.com";
                d.UserName = "maria";
            });

            var result = await _service.UpdateAsync(dto, "admin-id");

            result.Succeeded.Should().BeTrue();
            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.FirstName.Should().Be("María");
            reloaded.LastName.Should().Be("Gómez");
            reloaded.IdCard.Should().Be("nueva-cedula");
            reloaded.Email.Should().Be("maria@prueba.com");
            reloaded.UserName.Should().Be("maria");
            (await _host.UserManager.CheckPasswordAsync(reloaded, IdentityTestHost.DefaultPassword)).Should().BeTrue();
            (await _host.UserManager.IsInRoleAsync(reloaded, "Cliente")).Should().BeTrue();
        }

        [Fact]
        public async Task UpdateAsync_WithNewPassword_ChangesIt()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            var result = await _service.UpdateAsync(NewEditDto(user, d => d.Password = "Nueva123!"), "admin-id");

            result.Succeeded.Should().BeTrue();
            var reloaded = (await _host.ReloadAsync(user.Id))!;
            (await _host.UserManager.CheckPasswordAsync(reloaded, "Nueva123!")).Should().BeTrue();
            (await _host.UserManager.CheckPasswordAsync(reloaded, IdentityTestHost.DefaultPassword)).Should().BeFalse();
        }

        [Fact]
        public async Task UpdateAsync_WeakPassword_FailsAndLeavesTheProfileUntouched()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            var dto = NewEditDto(user, d =>
            {
                d.FirstName = "Cambiado";
                d.Password = "abc";
            });

            var result = await _service.UpdateAsync(dto, "admin-id");

            result.Succeeded.Should().BeFalse();
            result.Errors.Should().Contain(error => error.Contains("8 caracteres"));
            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.FirstName.Should().Be("cliente1");
            (await _host.UserManager.CheckPasswordAsync(reloaded, IdentityTestHost.DefaultPassword)).Should().BeTrue();
        }

        [Fact]
        public async Task UpdateAsync_AdditionalAmountForClient_IsAddedToThePrimaryAccount()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);

            await _service.UpdateAsync(NewEditDto(user, d => d.AdditionalAmount = 12000m), "admin-id");

            _savings.Verify(
                s => s.AddToPrimaryAccountAsync(user.Id, 12000m, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_AdditionalAmountForCashier_IsIgnored()
        {
            var user = await _host.CreateUserAsync("cajero1", Roles.Cajero);

            await _service.UpdateAsync(NewEditDto(user, d => d.AdditionalAmount = 12000m), "admin-id");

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
        public async Task SetStatusAsync_OwnAccount_ThrowsAndKeepsTheStatus()
        {
            var admin = await _host.CreateUserAsync("admin1", Roles.Administrador);

            Func<Task> act = () => _service.SetStatusAsync(admin.Id, false, admin.Id);

            await act.Should().ThrowAsync<BusinessException>().WithMessage(OwnStatus);
            (await _host.ReloadAsync(admin.Id))!.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task SetStatusAsync_UnknownUser_ThrowsNotFound()
        {
            Func<Task> act = () => _service.SetStatusAsync("no-existe", false, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task SetStatusAsync_CommerceUser_ThrowsNotFound()
        {
            var commerce = await _host.CreateUserAsync("comercio1", Roles.Comercio);

            Func<Task> act = () => _service.SetStatusAsync(commerce.Id, false, "admin-id");

            await act.Should().ThrowAsync<NotFoundException>();
            (await _host.ReloadAsync(commerce.Id))!.IsActive.Should().BeTrue();
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public async Task SetStatusAsync_ChangesOnlyTheStatus(bool initialStatus, bool newStatus)
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: initialStatus);

            await _service.SetStatusAsync(user.Id, newStatus, "admin-id");

            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.IsActive.Should().Be(newStatus);
            reloaded.UserName.Should().Be("cliente1");
            (await _host.UserManager.IsInRoleAsync(reloaded, "Cliente")).Should().BeTrue();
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
        private Task<AppUser?> FindAsync(string userName) => _host.UserManager.FindByNameAsync(userName);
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
        private void VerifyNoEmailSent() =>
            _email.Verify(
                e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);

        // Const messages
        private const string DuplicateIdCard = "Ya existe un usuario registrado con esta cédula.";
        private const string DuplicateEmail = "Ya existe un usuario registrado con este correo electrónico.";
        private const string DuplicateUserName = "Ya existe un usuario registrado con este nombre de usuario.";
        private const string InvalidRole = "El tipo de usuario debe ser Administrador, Cajero o Cliente.";
        private const string NegativeAmount = "El monto inicial no puede ser negativo.";
        private const string ActivationEmailFailed = "No fue posible enviar el correo de activación. Intente nuevamente más tarde.";
        private const string UserNotFound = "El usuario seleccionado no existe.";
        private const string OwnEdit = "No puede editar su propia cuenta desde este módulo.";
        private const string OwnStatus = "No puede modificar el estado de su propia cuenta.";
        private const string OtherIdCard = "Ya existe otro usuario registrado con esta cédula.";
        private const string OtherEmail = "Ya existe otro usuario registrado con este correo electrónico.";
        private const string OtherUserName = "Ya existe otro usuario registrado con este nombre de usuario.";
        private const string NegativeAdditional = "El monto adicional no puede ser negativo.";
        #endregion
    }
}