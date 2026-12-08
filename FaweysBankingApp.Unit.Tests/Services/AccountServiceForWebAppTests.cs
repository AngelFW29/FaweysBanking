using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using FaweysBankingApp.Unit.Tests.Common;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public class AccountServiceForWebAppTests : IDisposable
    {
        private readonly IdentityTestHost _host = new();
        private readonly Mock<IUserTokenService> _tokens = new();
        private readonly Mock<IEmailService> _email = new();
        private readonly Mock<SignInManager<AppUser>> _signInManager;
        private readonly AccountServiceForWebApp _service;

        public AccountServiceForWebAppTests()
        {
            _signInManager = new Mock<SignInManager<AppUser>>(
                _host.UserManager,
                Mock.Of<IHttpContextAccessor>(),
                Mock.Of<IUserClaimsPrincipalFactory<AppUser>>(),
                Mock.Of<IOptions<IdentityOptions>>(),
                Mock.Of<ILogger<SignInManager<AppUser>>>(),
                Mock.Of<IAuthenticationSchemeProvider>(),
                Mock.Of<IUserConfirmation<AppUser>>());

            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _tokens
                .Setup(t => t.CreateAsync(
                    It.IsAny<string>(), TokenType.PasswordReset, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("raw-token");

            _service = new AccountServiceForWebApp(
                _host.UserManager,
                _signInManager.Object,
                _tokens.Object,
                _email.Object,
                Options.Create(new AppLinksSettings { ResetPasswordUrl = "https://localhost/Account/ResetPassword" }));
        }

        public void Dispose() => _host.Dispose();

        #region LoginAsync

        [Theory]
        [InlineData(Roles.Administrador)]
        [InlineData(Roles.Cajero)]
        [InlineData(Roles.Cliente)]
        public async Task LoginAsync_ValidCredentialsOfWebRole_SignsInAndReturnsRole(Roles role)
        {
            var user = await _host.CreateUserAsync("usuario1", role);

            var result = await _service.LoginAsync(Login("usuario1"));

            result.Succeeded.Should().BeTrue();
            result.Role.Should().Be(role);
            _signInManager.Verify(
                s => s.SignInAsync(It.Is<AppUser>(u => u.Id == user.Id), false, It.IsAny<string?>()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_WrongPassword_FailsWithInvalidCredentials()
        {
            await _host.CreateUserAsync("usuario1", Roles.Cliente);

            var result = await _service.LoginAsync(Login("usuario1", "Incorrecta123!"));

            result.Succeeded.Should().BeFalse();
            result.ErrorMessage.Should().Be(InvalidCredentials);
            VerifyNoSignIn();
        }

        [Fact]
        public async Task LoginAsync_UnknownUser_FailsWithInvalidCredentials()
        {
            var result = await _service.LoginAsync(Login("nadie"));

            result.Succeeded.Should().BeFalse();
            result.ErrorMessage.Should().Be(InvalidCredentials);
            VerifyNoSignIn();
        }

        [Fact]
        public async Task LoginAsync_InactiveUserWithValidPassword_FailsWithInactiveMessage()
        {
            await _host.CreateUserAsync("usuario1", Roles.Cliente, isActive: false);

            var result = await _service.LoginAsync(Login("usuario1"));

            result.Succeeded.Should().BeFalse();
            result.ErrorMessage.Should().Be(Inactive);
            VerifyNoSignIn();
        }

        [Fact]
        public async Task LoginAsync_InactiveUserWithWrongPassword_DoesNotRevealTheInactiveState()
        {
            await _host.CreateUserAsync("usuario1", Roles.Cliente, isActive: false);

            var result = await _service.LoginAsync(Login("usuario1", "Incorrecta123!"));

            result.ErrorMessage.Should().Be(InvalidCredentials);
        }

        [Fact]
        public async Task LoginAsync_CommerceUser_IsNotAllowedInTheWebApp()
        {
            await _host.CreateUserAsync("comercio1", Roles.Comercio);

            var result = await _service.LoginAsync(Login("comercio1"));

            result.Succeeded.Should().BeFalse();
            result.ErrorMessage.Should().Be(RoleNotAllowed);
            VerifyNoSignIn();
        }

        [Fact]
        public async Task LoginAsync_UserWithoutRole_IsNotAllowed()
        {
            await _host.CreateUserAsync("sinrol");

            var result = await _service.LoginAsync(Login("sinrol"));

            result.ErrorMessage.Should().Be(RoleNotAllowed);
            VerifyNoSignIn();
        }
        #endregion

        #region LogoutAsync 

        [Fact]
        public async Task LogoutAsync_SignsTheUserOut()
        {
            await _service.LogoutAsync();

            _signInManager.Verify(s => s.SignOutAsync(), Times.Once);
        }
        #endregion

        #region ActivateAccountAsync 

        [Fact]
        public async Task ActivateAccountAsync_ValidToken_ActivatesUserAndMarksTokenAsUsed()
        {
            var user = await _host.CreateUserAsync("nuevo", Roles.Cliente, isActive: false);
            SetupToken(TokenType.Activation, TokenValidationStatus.Valid, user.Id, 7);

            var result = await _service.ActivateAccountAsync("raw-token");

            result.Succeeded.Should().BeTrue();
            result.Message.Should().Be(ActivationSuccess);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeTrue();
            _tokens.Verify(t => t.MarkAsUsedAsync(7, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ActivateAccountAsync_UsedToken_FailsWithUsedMessage()
        {
            var user = await _host.CreateUserAsync("nuevo", Roles.Cliente, isActive: false);
            SetupToken(TokenType.Activation, TokenValidationStatus.Used, user.Id, 7);

            var result = await _service.ActivateAccountAsync("raw-token");

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(UsedActivation);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
        }

        [Theory]
        [InlineData(TokenValidationStatus.Invalid)]
        [InlineData(TokenValidationStatus.Expired)]
        public async Task ActivateAccountAsync_InvalidOrExpiredToken_FailsWithInvalidMessage(TokenValidationStatus status)
        {
            SetupToken(TokenType.Activation, status);

            var result = await _service.ActivateAccountAsync("raw-token");

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(InvalidActivation);
            VerifyTokenNotMarkedAsUsed();
        }

        [Fact]
        public async Task ActivateAccountAsync_TokenOfMissingUser_FailsWithInvalidMessage()
        {
            SetupToken(TokenType.Activation, TokenValidationStatus.Valid, "no-existe", 7);

            var result = await _service.ActivateAccountAsync("raw-token");

            result.Message.Should().Be(InvalidActivation);
            VerifyTokenNotMarkedAsUsed();
        }

        [Fact]
        public async Task ActivateAccountAsync_AlreadyActiveUser_FailsWithUsedMessage()
        {
            var user = await _host.CreateUserAsync("activo", Roles.Cliente, isActive: true);
            SetupToken(TokenType.Activation, TokenValidationStatus.Valid, user.Id, 7);

            var result = await _service.ActivateAccountAsync("raw-token");

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(UsedActivation);
            VerifyTokenNotMarkedAsUsed();
        }
        #endregion

        #region RequestPasswordResetAsync

        [Fact]
        public async Task RequestPasswordResetAsync_UnknownUser_FailsWithoutSendingEmail()
        {
            var result = await _service.RequestPasswordResetAsync("nadie");

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(UserNotFound);
            _email.Verify(
                e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task RequestPasswordResetAsync_UserWithoutEmail_FailsWithoutDeactivatingTheAccount()
        {
            var user = await _host.CreateUserAsync("sincorreo", Roles.Cliente, hasEmail: false);

            var result = await _service.RequestPasswordResetAsync("sincorreo");

            result.Message.Should().Be(NoEmail);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task RequestPasswordResetAsync_CommerceUser_IsNotAllowed()
        {
            var user = await _host.CreateUserAsync("comercio1", Roles.Comercio);

            var result = await _service.RequestPasswordResetAsync("comercio1");

            result.Message.Should().Be(RoleNotAllowed);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeTrue();
            _tokens.Verify(
                t => t.CreateAsync(It.IsAny<string>(), It.IsAny<TokenType>(), It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task RequestPasswordResetAsync_ValidUser_DeactivatesAccountCreatesTokenAndSendsLink()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente);
            string? body = null;
            _email
                .Setup(e => e.SendAsync(
                    user.Email!, "Restablecimiento de contraseña", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, emailBody, _) => body = emailBody)
                .ReturnsAsync(true);

            var result = await _service.RequestPasswordResetAsync("cliente1");

            result.Succeeded.Should().BeTrue();
            result.Message.Should().Be(ResetRequestSent);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
            _tokens.Verify(
                t => t.CreateAsync(user.Id, TokenType.PasswordReset, TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()),
                Times.Once);
            body.Should().Contain("https://localhost/Account/ResetPassword?token=raw-token").And.Contain("30 minutos");
        }

        [Fact]
        public async Task RequestPasswordResetAsync_EmailFails_RestoresTheActiveAccount()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: true);
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var result = await _service.RequestPasswordResetAsync("cliente1");

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(ResetEmailFailed);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeTrue();
        }

        [Fact]
        public async Task RequestPasswordResetAsync_EmailFailsForInactiveUser_KeepsItInactive()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: false);
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            await _service.RequestPasswordResetAsync("cliente1");

            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
        }
        #endregion

        #region ValidatePasswordResetTokenAsync 

        [Theory]
        [InlineData(TokenValidationStatus.Valid, true, "")]
        [InlineData(TokenValidationStatus.Used, false, UsedReset)]
        [InlineData(TokenValidationStatus.Expired, false, ExpiredReset)]
        [InlineData(TokenValidationStatus.Invalid, false, InvalidReset)]
        public async Task ValidatePasswordResetTokenAsync_ReturnsTheMessageOfEachStatus(
            TokenValidationStatus status, bool succeeded, string expectedMessage)
        {
            SetupToken(TokenType.PasswordReset, status, "user-1", 3);

            var result = await _service.ValidatePasswordResetTokenAsync("raw-token");

            result.Succeeded.Should().Be(succeeded);
            result.Message.Should().Be(expectedMessage);
        }
        #endregion

        #region ResetPasswordAsync

        [Theory]
        [InlineData(TokenValidationStatus.Used, UsedReset)]
        [InlineData(TokenValidationStatus.Expired, ExpiredReset)]
        [InlineData(TokenValidationStatus.Invalid, InvalidReset)]
        public async Task ResetPasswordAsync_UnusableToken_FailsAndChangesNothing(
            TokenValidationStatus status, string expectedMessage)
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: false);
            SetupToken(TokenType.PasswordReset, status, user.Id, 9);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { Token = "raw-token", Password = "Nueva123!" });

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(expectedMessage);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
            VerifyTokenNotMarkedAsUsed();
        }

        [Fact]
        public async Task ResetPasswordAsync_ValidToken_ChangesPasswordActivatesUserAndMarksTokenAsUsed()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: false);
            SetupToken(TokenType.PasswordReset, TokenValidationStatus.Valid, user.Id, 9);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { Token = "raw-token", Password = "Nueva123!" });

            result.Succeeded.Should().BeTrue();
            result.Message.Should().Be(ResetSuccess);
            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.IsActive.Should().BeTrue();
            (await _host.UserManager.CheckPasswordAsync(reloaded, "Nueva123!")).Should().BeTrue();
            (await _host.UserManager.CheckPasswordAsync(reloaded, IdentityTestHost.DefaultPassword)).Should().BeFalse();
            _tokens.Verify(t => t.MarkAsUsedAsync(9, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_WeakPassword_FailsWithSpanishMessageAndKeepsTheTokenUsable()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: false);
            SetupToken(TokenType.PasswordReset, TokenValidationStatus.Valid, user.Id, 9);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { Token = "raw-token", Password = "abc" });

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Contain("8 caracteres");
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
            VerifyTokenNotMarkedAsUsed();
        }

        [Fact]
        public async Task ResetPasswordAsync_UserIdOfAnotherUser_IsRejected()
        {
            var user = await _host.CreateUserAsync("cliente1", Roles.Cliente, isActive: false);
            SetupToken(TokenType.PasswordReset, TokenValidationStatus.Valid, user.Id, 9);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { UserId = "otro-usuario", Token = "raw-token", Password = "Nueva123!" });

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(InvalidReset);
            VerifyTokenNotMarkedAsUsed();
        }

        [Fact]
        public async Task ResetPasswordAsync_TokenOfMissingUser_FailsWithInvalidMessage()
        {
            SetupToken(TokenType.PasswordReset, TokenValidationStatus.Valid, "no-existe", 9);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { Token = "raw-token", Password = "Nueva123!" });

            result.Message.Should().Be(InvalidReset);
            VerifyTokenNotMarkedAsUsed();
        }
        #endregion

        #region Test Data Helpers

        private static LoginDto Login(string userName, string password = IdentityTestHost.DefaultPassword) =>
            new() { UserName = userName, Password = password };

        private void SetupToken(TokenType type, TokenValidationStatus status, string? userId = null, int? tokenId = null) =>
            _tokens
                .Setup(t => t.ValidateAsync("raw-token", type, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TokenValidationResultDto(status, userId, tokenId));

        private void VerifyNoSignIn() =>
            _signInManager.Verify(
                s => s.SignInAsync(It.IsAny<AppUser>(), It.IsAny<bool>(), It.IsAny<string?>()), Times.Never);

        private void VerifyTokenNotMarkedAsUsed() =>
            _tokens.Verify(t => t.MarkAsUsedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);

        // Const messages
        private const string InvalidCredentials = "Los datos de acceso son inválidos.";
        private const string Inactive = "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
        private const string RoleNotAllowed = "Este usuario no tiene permisos para acceder a la aplicación web.";
        private const string ActivationSuccess = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesión.";
        private const string InvalidActivation = "El enlace de activación no es válido.";
        private const string UsedActivation = "Este enlace de activación ya fue utilizado.";
        private const string UserNotFound = "No existe un usuario registrado con este nombre de usuario.";
        private const string NoEmail = "Este usuario no tiene un correo electrónico registrado. No es posible enviar la solicitud de restablecimiento.";
        private const string ResetRequestSent = "Se ha enviado un enlace de restablecimiento de contraseña al correo electrónico registrado.";
        private const string ResetEmailFailed = "No fue posible enviar el correo de restablecimiento. Intente nuevamente más tarde.";
        private const string InvalidReset = "El enlace de restablecimiento no es válido.";
        private const string ExpiredReset = "El enlace de restablecimiento ha expirado. Solicite un nuevo restablecimiento de contraseña.";
        private const string UsedReset = "Este enlace de restablecimiento ya fue utilizado.";
        private const string ResetSuccess = "Su contraseña ha sido restablecida correctamente. Ya puede iniciar sesión.";
        #endregion
    }
}
