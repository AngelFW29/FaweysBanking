using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Services;
using FaweysBankingApp.Unit.Tests.Common;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public class AccountServiceForWebApiTests : IDisposable
    {
        private readonly IdentityTestHost _host = new();
        private readonly Mock<IUserTokenService> _tokens = new();
        private readonly Mock<IEmailService> _email = new();
        private readonly Mock<IJwtService> _jwt = new();
        private readonly AccountServiceForWebApi _service;

        public AccountServiceForWebApiTests()
        {
            _jwt
                .Setup(j => j.GenerateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns("jwt-token");
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);
            _tokens
                .Setup(t => t.CreateAsync(
                    It.IsAny<string>(), TokenType.PasswordReset, It.IsAny<TimeSpan?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync("raw-token");

            _service = new AccountServiceForWebApi(_host.UserManager, _tokens.Object, _email.Object, _jwt.Object);
        }

        public void Dispose() => _host.Dispose();

        #region LoginAsync 

        [Theory]
        [InlineData(Roles.Administrador)]
        [InlineData(Roles.Comercio)]
        public async Task LoginAsync_ApiRole_ReturnsJwtBuiltWithUserDataAndRole(Roles role)
        {
            var user = await _host.CreateUserAsync("usuario1", role);

            var jwt = await _service.LoginAsync(Login("usuario1"));

            jwt.Should().Be("jwt-token");
            _jwt.Verify(j => j.GenerateToken(user.Id, "usuario1", role.ToString()), Times.Once);
        }

        [Fact]
        public async Task LoginAsync_UnknownUser_ThrowsUnauthorized()
        {
            Func<Task> act = () => _service.LoginAsync(Login("nadie"));

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage(InvalidCredentials);
        }

        [Fact]
        public async Task LoginAsync_WrongPassword_ThrowsUnauthorizedWithoutIssuingAToken()
        {
            await _host.CreateUserAsync("usuario1", Roles.Administrador);

            Func<Task> act = () => _service.LoginAsync(Login("usuario1", "Incorrecta123!"));

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage(InvalidCredentials);
            _jwt.Verify(
                j => j.GenerateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task LoginAsync_InactiveUser_ThrowsUnauthorizedWithInactiveMessage()
        {
            await _host.CreateUserAsync("usuario1", Roles.Administrador, isActive: false);

            Func<Task> act = () => _service.LoginAsync(Login("usuario1"));

            await act.Should().ThrowAsync<UnauthorizedException>().WithMessage(Inactive);
            _jwt.Verify(
                j => j.GenerateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Theory]
        [InlineData(Roles.Cajero)]
        [InlineData(Roles.Cliente)]
        public async Task LoginAsync_WebOnlyRole_ThrowsForbidden(Roles role)
        {
            await _host.CreateUserAsync("usuario1", role);

            Func<Task> act = () => _service.LoginAsync(Login("usuario1"));

            await act.Should().ThrowAsync<ForbiddenException>().WithMessage(RoleNotAllowed);
            _jwt.Verify(
                j => j.GenerateToken(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }
        #endregion

        #region RequestPasswordResetTokenAsync

        [Fact]
        public async Task RequestPasswordResetTokenAsync_UnknownUser_ThrowsBusinessException()
        {
            Func<Task> act = () => _service.RequestPasswordResetTokenAsync("nadie");

            await act.Should().ThrowAsync<BusinessException>().WithMessage(UserNotFound);
        }

        [Fact]
        public async Task RequestPasswordResetTokenAsync_UserWithoutEmail_ThrowsBusinessException()
        {
            await _host.CreateUserAsync("sincorreo", Roles.Administrador, hasEmail: false);

            Func<Task> act = () => _service.RequestPasswordResetTokenAsync("sincorreo");

            await act.Should().ThrowAsync<BusinessException>().WithMessage(NoEmail);
        }

        [Fact]
        public async Task RequestPasswordResetTokenAsync_WebOnlyRole_ThrowsBusinessException()
        {
            await _host.CreateUserAsync("cajero1", Roles.Cajero);

            Func<Task> act = () => _service.RequestPasswordResetTokenAsync("cajero1");

            await act.Should().ThrowAsync<BusinessException>().WithMessage(RoleNotAllowed);
        }

        [Fact]
        public async Task RequestPasswordResetTokenAsync_ValidUser_SendsTheTokenInTheBodyWithoutALink()
        {
            var user = await _host.CreateUserAsync("admin1", Roles.Administrador);
            string? body = null;
            _email
                .Setup(e => e.SendAsync(
                    user.Email!, "Token de restablecimiento de contraseña", It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, string, string, CancellationToken>((_, _, emailBody, _) => body = emailBody)
                .ReturnsAsync(true);

            await _service.RequestPasswordResetTokenAsync("admin1");

            body.Should().Contain("raw-token");
            body.Should().NotContain("href");
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeFalse();
            _tokens.Verify(
                t => t.CreateAsync(user.Id, TokenType.PasswordReset, TimeSpan.FromMinutes(30), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RequestPasswordResetTokenAsync_EmailFails_ThrowsAndRestoresTheAccount()
        {
            var user = await _host.CreateUserAsync("admin1", Roles.Administrador, isActive: true);
            _email
                .Setup(e => e.SendAsync(
                    It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            Func<Task> act = () => _service.RequestPasswordResetTokenAsync("admin1");

            await act.Should().ThrowAsync<BusinessException>().WithMessage(ResetEmailFailed);
            (await _host.ReloadAsync(user.Id))!.IsActive.Should().BeTrue();
        }
        #endregion

        #region ResetPasswordAsync

        [Fact]
        public async Task ResetPasswordAsync_TokenBelongsToTheGivenUser_ChangesThePassword()
        {
            var user = await _host.CreateUserAsync("admin1", Roles.Administrador, isActive: false);
            SetupResetToken(TokenValidationStatus.Valid, user.Id, 4);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { UserId = user.Id, Token = "raw-token", Password = "Nueva123!" });

            result.Succeeded.Should().BeTrue();
            var reloaded = (await _host.ReloadAsync(user.Id))!;
            reloaded.IsActive.Should().BeTrue();
            (await _host.UserManager.CheckPasswordAsync(reloaded, "Nueva123!")).Should().BeTrue();
            _tokens.Verify(t => t.MarkAsUsedAsync(4, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPasswordAsync_TokenBelongsToAnotherUser_IsRejected()
        {
            var owner = await _host.CreateUserAsync("admin1", Roles.Administrador, isActive: false);
            var other = await _host.CreateUserAsync("admin2", Roles.Administrador, isActive: false);
            SetupResetToken(TokenValidationStatus.Valid, owner.Id, 4);

            var result = await _service.ResetPasswordAsync(
                new ResetPasswordDto { UserId = other.Id, Token = "raw-token", Password = "Nueva123!" });

            result.Succeeded.Should().BeFalse();
            result.Message.Should().Be(InvalidReset);
            (await _host.ReloadAsync(other.Id))!.IsActive.Should().BeFalse();
            _tokens.Verify(t => t.MarkAsUsedAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        #endregion

        #region Test Data Helpers
        private static LoginDto Login(string userName, string password = IdentityTestHost.DefaultPassword) =>
            new() { UserName = userName, Password = password };
        private void SetupResetToken(TokenValidationStatus status, string? userId, int? tokenId) =>
            _tokens
                .Setup(t => t.ValidateAsync("raw-token", TokenType.PasswordReset, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TokenValidationResultDto(status, userId, tokenId));

        private const string InvalidCredentials = "Los datos de acceso son inválidos.";
        private const string Inactive = "Su cuenta se encuentra inactiva. Debe activar su cuenta antes de iniciar sesión.";
        private const string RoleNotAllowed = "Este usuario no tiene permisos para utilizar la API.";
        private const string UserNotFound = "No existe un usuario registrado con este nombre de usuario.";
        private const string NoEmail = "Este usuario no tiene un correo electrónico registrado. No es posible enviar la solicitud de restablecimiento.";
        private const string ResetEmailFailed = "No fue posible enviar el correo de restablecimiento. Intente nuevamente más tarde.";
        private const string InvalidReset = "El enlace de restablecimiento no es válido.";
        #endregion
    }
}