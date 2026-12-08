using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public abstract class BaseAccountService : IAccountService
    {
        protected readonly UserManager<AppUser> UserManager;
        protected readonly IUserTokenService TokenService;
        protected readonly IEmailService EmailService;
        protected BaseAccountService(UserManager<AppUser> userManager, IUserTokenService tokenService, IEmailService emailService)
        {
            UserManager = userManager;
            TokenService = tokenService;
            EmailService = emailService;
        }

        public async Task<AccountResultDto> ActivateAccountAsync(string token, CancellationToken cancellationToken = default)
        {
            var validation = await TokenService.ValidateAsync(token, TokenType.Activation, cancellationToken);

            if (validation.Status == TokenValidationStatus.Used)
                return AccountResultDto.Failure(UsedActivationLinkMessage);

            if (validation.Status != TokenValidationStatus.Valid)
                return AccountResultDto.Failure(InvalidActivationLinkMessage);

            var user = await UserManager.FindByIdAsync(validation.UserId!);
            if (user is null)
                return AccountResultDto.Failure(InvalidActivationLinkMessage);

            if (user.IsActive)
                return AccountResultDto.Failure(UsedActivationLinkMessage);

            user.IsActive = true;
            await UpdateUserAsync(user);

            await TokenService.MarkAsUsedAsync(validation.TokenId!.Value, cancellationToken);
            return AccountResultDto.Success(ActivationSuccessMessage);
        }
        public async Task<AccountResultDto> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var validation = await TokenService.ValidateAsync(dto.Token, TokenType.PasswordReset, cancellationToken);
            var failureMessage = GetResetFailureMessage(validation.Status);
            if (failureMessage is not null)
                return AccountResultDto.Failure(failureMessage);

            if (dto.UserId is not null && dto.UserId != validation.UserId)
                return AccountResultDto.Failure(InvalidResetLinkMessage);

            var user = await UserManager.FindByIdAsync(validation.UserId!);
            if (user is null)
                return AccountResultDto.Failure(InvalidResetLinkMessage);

            var identityToken = await UserManager.GeneratePasswordResetTokenAsync(user);
            var result = await UserManager.ResetPasswordAsync(user, identityToken, dto.Password);
            if (!result.Succeeded)
            {
                return AccountResultDto.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            user.IsActive = true;
            await UpdateUserAsync(user);

            await TokenService.MarkAsUsedAsync(validation.TokenId!.Value, cancellationToken);
            return AccountResultDto.Success(ResetSuccessMessage);
        }
        protected async Task<AccountResultDto> ValidateResetTokenAsync(string token, CancellationToken cancellationToken)
        {
            var validation = await TokenService.ValidateAsync(token, TokenType.PasswordReset, cancellationToken);
            var failureMessage = GetResetFailureMessage(validation.Status);

            return failureMessage is null
                ? AccountResultDto.Success()
                : AccountResultDto.Failure(failureMessage);
        }
        protected async Task<(AppUser? User, string? Error)> FindResettableUserAsync(string userName, IEnumerable<Roles> allowedRoles, string roleNotAllowedMessage)
        {
            var user = await UserManager.FindByNameAsync(userName);
            if (user is null)
                return (null, UserNotFoundMessage);

            if (string.IsNullOrWhiteSpace(user.Email))
                return (null, NoEmailMessage);

            if (await FindAllowedRoleAsync(user, allowedRoles) is null)
                return (null, roleNotAllowedMessage);

            return (user, null);
        }
        protected async Task<bool> SendPasswordResetAsync(AppUser user, string subject, Func<string, string> buildBody, CancellationToken cancellationToken)
        {
            var wasActive = user.IsActive;
            user.IsActive = false;
            await UpdateUserAsync(user);

            var rawToken = await TokenService.CreateAsync(user.Id, TokenType.PasswordReset, ResetTokenLifetime, cancellationToken);

            var sent = await EmailService.SendAsync(user.Email!, subject, buildBody(rawToken), cancellationToken);
            if (!sent)
            {
                user.IsActive = wasActive;
                await UpdateUserAsync(user);
            }

            return sent;
        }
        protected async Task<Roles?> FindAllowedRoleAsync(AppUser user, IEnumerable<Roles> allowedRoles)
        {
            var userRoles = await UserManager.GetRolesAsync(user);

            foreach (var role in allowedRoles)
            {
                if (userRoles.Contains(role.ToString()))
                {
                    return role;
                }
            }

            return null;
        }
        protected async Task UpdateUserAsync(AppUser user)
        {
            var result = await UserManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException($"El usuario '{user.UserName}' no pudo ser actualizado.");
        }

        #region Private method & const messages
        private static string? GetResetFailureMessage(TokenValidationStatus status) => status switch
        {
            TokenValidationStatus.Valid => null,
            TokenValidationStatus.Used => UsedResetLinkMessage,
            TokenValidationStatus.Expired => ExpiredResetLinkMessage,
            _ => InvalidResetLinkMessage
        };
        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(30);
        protected const string InvalidCredentialsMessage = "Los datos de acceso son inválidos.";
        protected const string UserNotFoundMessage = "No existe un usuario registrado con este nombre de usuario.";
        protected const string NoEmailMessage = "Este usuario no tiene un correo electrónico registrado. No es posible enviar la solicitud de restablecimiento.";
        protected const string ResetEmailFailedMessage = "No fue posible enviar el correo de restablecimiento. Intente nuevamente más tarde.";
        private const string ActivationSuccessMessage = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesión.";
        private const string InvalidActivationLinkMessage = "El enlace de activación no es válido.";
        private const string UsedActivationLinkMessage = "Este enlace de activación ya fue utilizado.";
        private const string InvalidResetLinkMessage = "El enlace de restablecimiento no es válido.";
        private const string ExpiredResetLinkMessage = "El enlace de restablecimiento ha expirado. Solicite un nuevo restablecimiento de contraseña.";
        private const string UsedResetLinkMessage = "Este enlace de restablecimiento ya fue utilizado.";
        private const string ResetSuccessMessage = "Su contraseña ha sido restablecida correctamente. Ya puede iniciar sesión.";
        #endregion
    }
}