using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Net;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class AccountServiceForWebApp : IWebAccountService
    {
        private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(30);
        private static readonly Roles[] WebRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IUserTokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly AppLinksSettings _links;

        public AccountServiceForWebApp(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
            IUserTokenService tokenService, IEmailService emailService, IOptions<AppLinksSettings> links)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;
            _emailService = emailService;
            _links = links.Value;
        }

        public async Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByNameAsync(dto.UserName);
            if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
                return LoginResultDto.Failure(InvalidCredentialsMessage);

            if (!user.IsActive)
                return LoginResultDto.Failure(InactiveAccountMessage);

            var role = await GetWebRoleAsync(user);
            if (role is null)
                return LoginResultDto.Failure(RoleNotAllowedMessage);

            await _signInManager.SignInAsync(user, isPersistent: false);
            return LoginResultDto.Success(role.Value);
        }
        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<AccountResultDto> ActivateAccountAsync(string token, CancellationToken cancellationToken = default)
        {
            var validation = await _tokenService.ValidateAsync(token, TokenType.Activation, cancellationToken);

            if (validation.Status == TokenValidationStatus.Used)
                return AccountResultDto.Failure(UsedActivationLinkMessage);

            if (validation.Status != TokenValidationStatus.Valid)
                return AccountResultDto.Failure(InvalidActivationLinkMessage);

            var user = await _userManager.FindByIdAsync(validation.UserId!);
            if (user is null)
                return AccountResultDto.Failure(InvalidActivationLinkMessage);

            if (user.IsActive)
                return AccountResultDto.Failure(UsedActivationLinkMessage);

            user.IsActive = true;
            await UpdateUserAsync(user);

            await _tokenService.MarkAsUsedAsync(validation.TokenId!.Value, cancellationToken);
            return AccountResultDto.Success(ActivationSuccessMessage);
        }
        public async Task<AccountResultDto> RequestPasswordResetAsync(string userName, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user is null)
                return AccountResultDto.Failure(UserNotFoundMessage);

            if (string.IsNullOrWhiteSpace(user.Email))
                return AccountResultDto.Failure(NoEmailMessage);

            if (await GetWebRoleAsync(user) is null)
                return AccountResultDto.Failure(RoleNotAllowedMessage);

            var wasActive = user.IsActive;
            user.IsActive = false;
            await UpdateUserAsync(user);

            var rawToken = await _tokenService.CreateAsync(
                user.Id, TokenType.PasswordReset, ResetTokenLifetime, cancellationToken);
            var link = $"{_links.ResetPasswordUrl}?token={Uri.EscapeDataString(rawToken)}";

            var sent = await _emailService.SendAsync(
                user.Email, "Restablecimiento de contraseña", BuildResetEmail(user, link), cancellationToken);

            if (!sent)
            {
                user.IsActive = wasActive;
                await UpdateUserAsync(user);
                return AccountResultDto.Failure(ResetEmailFailedMessage);
            }

            return AccountResultDto.Success(ResetRequestSentMessage);
        }
        public async Task<AccountResultDto> ValidatePasswordResetTokenAsync(string token, CancellationToken cancellationToken = default)
        {
            var validation = await _tokenService.ValidateAsync(token, TokenType.PasswordReset, cancellationToken);
            var failureMessage = GetResetFailureMessage(validation.Status);

            return failureMessage is null
                ? AccountResultDto.Success()
                : AccountResultDto.Failure(failureMessage);
        }
        public async Task<AccountResultDto> ResetPasswordAsync(ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var validation = await _tokenService.ValidateAsync(dto.Token, TokenType.PasswordReset, cancellationToken);

            var failureMessage = GetResetFailureMessage(validation.Status);
            if (failureMessage is not null)
                return AccountResultDto.Failure(failureMessage);

            var user = await _userManager.FindByIdAsync(validation.UserId!);
            if (user is null)
                return AccountResultDto.Failure(InvalidResetLinkMessage);

            var identityToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, identityToken, dto.Password);
            if (!result.Succeeded)
                return AccountResultDto.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));

            user.IsActive = true;
            await UpdateUserAsync(user);

            await _tokenService.MarkAsUsedAsync(validation.TokenId!.Value, cancellationToken);
            return AccountResultDto.Success(ResetSuccessMessage);
        }


        #region Private methods & const
        private async Task UpdateUserAsync(AppUser user)
        {
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"The user '{user.UserName}' could not be updated.");
            }
        }
        private async Task<Roles?> GetWebRoleAsync(AppUser user)
        {
            var userRoles = await _userManager.GetRolesAsync(user);

            foreach (var webRole in WebRoles)
            {
                if (userRoles.Contains(webRole.ToString()))
                {
                    return webRole;
                }
            }
            return null;
        }
        private static string? GetResetFailureMessage(TokenValidationStatus status) => status switch
        {
            TokenValidationStatus.Valid => null,
            TokenValidationStatus.Used => UsedResetLinkMessage,
            TokenValidationStatus.Expired => ExpiredResetLinkMessage,
            _ => InvalidResetLinkMessage
        };
        private static string BuildResetEmail(AppUser user, string link)
        {
            var name = WebUtility.HtmlEncode(user.FirstName);
            var safeLink = WebUtility.HtmlEncode(link);

            return $"""
                <p>Hola {name},</p>
                <p>Hemos recibido una solicitud para restablecer la contraseña de su cuenta.</p>
                <p>Para continuar, haga clic en el siguiente enlace:</p>
                <p><a href="{safeLink}">Restablecer contraseña</a></p>
                <p>Este enlace tendrá una vigencia de 30 minutos.</p>
                <p>Si usted no solicitó este cambio, ignore este mensaje.</p>
                """;
        }

        // Const
        private const string InvalidCredentialsMessage = "Los datos de acceso son inválidos.";
        private const string InactiveAccountMessage = "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
        private const string RoleNotAllowedMessage = "Este usuario no tiene permisos para acceder a la aplicación web.";
        private const string ActivationSuccessMessage = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesión.";
        private const string InvalidActivationLinkMessage = "El enlace de activación no es válido.";
        private const string UsedActivationLinkMessage = "Este enlace de activación ya fue utilizado.";

        private const string UserNotFoundMessage = "No existe un usuario registrado con este nombre de usuario.";
        private const string NoEmailMessage = "Este usuario no tiene un correo electrónico registrado. No es posible enviar la solicitud de restablecimiento.";
        private const string ResetRequestSentMessage = "Se ha enviado un enlace de restablecimiento de contraseña al correo electrónico registrado.";
        private const string ResetEmailFailedMessage = "No fue posible enviar el correo de restablecimiento. Intente nuevamente más tarde.";
        private const string InvalidResetLinkMessage = "El enlace de restablecimiento no es válido.";
        private const string ExpiredResetLinkMessage = "El enlace de restablecimiento ha expirado. Solicite un nuevo restablecimiento de contraseña.";
        private const string UsedResetLinkMessage = "Este enlace de restablecimiento ya fue utilizado.";
        private const string ResetSuccessMessage = "Su contraseña ha sido restablecida correctamente. Ya puede iniciar sesión.";
        #endregion
    }
}