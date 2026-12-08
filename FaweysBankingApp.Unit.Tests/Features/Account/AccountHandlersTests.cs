using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Features.Account.Commands;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Features.Account
{
    public class AccountHandlersTests
    {
        private readonly Mock<IApiAccountService> _accountService = new();

        #region Login

        [Fact]
        public async Task Login_ValidCredentials_ReturnsJwt()
        {
            _accountService
                .Setup(s => s.LoginAsync(
                    It.Is<LoginDto>(d => d.UserName == "admin" && d.Password == "123P@$$word!"),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync("jwt-token");
            var handler = new LoginCommandHandler(_accountService.Object);

            var result = await handler.Handle(new LoginCommand("admin", "123P@$$word!"), CancellationToken.None);

            result.Jwt.Should().Be("jwt-token");
        }

        [Fact]
        public async Task Login_ServiceRejectsCredentials_PropagatesUnauthorized()
        {
            _accountService
                .Setup(s => s.LoginAsync(It.IsAny<LoginDto>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new UnauthorizedException("Los datos de acceso son inválidos."));
            var handler = new LoginCommandHandler(_accountService.Object);

            Func<Task> act = () => handler.Handle(new LoginCommand("admin", "mala"), CancellationToken.None);

            await act.Should().ThrowAsync<UnauthorizedException>()
                .WithMessage("Los datos de acceso son inválidos.");
        }
        #endregion

        #region Confirm

        [Fact]
        public async Task Confirm_ValidToken_Completes()
        {
            _accountService
                .Setup(s => s.ActivateAccountAsync("token-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountResultDto.Success("Cuenta activada."));
            var handler = new ConfirmAccountCommandHandler(_accountService.Object);

            Func<Task> act = () => handler.Handle(new ConfirmAccountCommand("token-1"), CancellationToken.None);

            await act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task Confirm_ServiceFails_ThrowsBusinessExceptionWithServiceMessage()
        {
            _accountService
                .Setup(s => s.ActivateAccountAsync("token-1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountResultDto.Failure("El enlace de activación no es válido."));
            var handler = new ConfirmAccountCommandHandler(_accountService.Object);

            Func<Task> act = () => handler.Handle(new ConfirmAccountCommand("token-1"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>()
                .WithMessage("El enlace de activación no es válido.");
        }
        #endregion

        #region GetResetToken

        [Fact]
        public async Task GetResetToken_CallsServiceWithUserName()
        {
            _accountService
                .Setup(s => s.RequestPasswordResetTokenAsync("admin", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var handler = new GetResetTokenCommandHandler(_accountService.Object);

            await handler.Handle(new GetResetTokenCommand("admin"), CancellationToken.None);

            _accountService.Verify(
                s => s.RequestPasswordResetTokenAsync("admin", It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task GetResetToken_ServiceFails_PropagatesException()
        {
            _accountService
                .Setup(s => s.RequestPasswordResetTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new BusinessException("No existe un usuario registrado con este nombre de usuario."));
            var handler = new GetResetTokenCommandHandler(_accountService.Object);

            Func<Task> act = () => handler.Handle(new GetResetTokenCommand("nadie"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>();
        }
        #endregion

        #region ResetPassword

        [Fact]
        public async Task ResetPassword_ValidCommand_SendsDataToService()
        {
            _accountService
                .Setup(s => s.ResetPasswordAsync(
                    It.Is<ResetPasswordDto>(d =>
                        d.UserId == "user-id" && d.Token == "token-1" && d.Password == "Nueva123!"),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountResultDto.Success("Contraseña restablecida."));
            var handler = new ResetPasswordCommandHandler(_accountService.Object);

            await handler.Handle(
                new ResetPasswordCommand("user-id", "token-1", "Nueva123!", "Nueva123!"), CancellationToken.None);

            _accountService.Verify(
                s => s.ResetPasswordAsync(It.IsAny<ResetPasswordDto>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ResetPassword_ServiceFails_ThrowsBusinessExceptionWithServiceMessage()
        {
            _accountService
                .Setup(s => s.ResetPasswordAsync(It.IsAny<ResetPasswordDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(AccountResultDto.Failure("Este enlace de restablecimiento ya fue utilizado."));
            var handler = new ResetPasswordCommandHandler(_accountService.Object);

            Func<Task> act = () => handler.Handle(
                new ResetPasswordCommand("user-id", "token-1", "Nueva123!", "Nueva123!"), CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>()
                .WithMessage("Este enlace de restablecimiento ya fue utilizado.");
        }
        #endregion
    }
}