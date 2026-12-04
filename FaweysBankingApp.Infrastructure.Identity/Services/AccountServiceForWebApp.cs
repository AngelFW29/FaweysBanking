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
    public class AccountServiceForWebApp : BaseAccountService, IWebAccountService
    {
        private static readonly Roles[] WebRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];
        private readonly SignInManager<AppUser> _signInManager;
        private readonly AppLinksSettings _links;

        public AccountServiceForWebApp(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
            IUserTokenService tokenService, IEmailService emailService, IOptions<AppLinksSettings> links)
            : base(userManager, tokenService, emailService)
        {
            _signInManager = signInManager;
            _links = links.Value;
        }

        public async Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var user = await UserManager.FindByNameAsync(dto.UserName);
            if (user is null || !await UserManager.CheckPasswordAsync(user, dto.Password))
            {
                return LoginResultDto.Failure(InvalidCredentialsMessage);
            }

            if (!user.IsActive)
            {
                return LoginResultDto.Failure(InactiveAccountMessage);
            }

            var role = await FindAllowedRoleAsync(user, WebRoles);
            if (role is null)
            {
                return LoginResultDto.Failure(RoleNotAllowedMessage);
            }

            await _signInManager.SignInAsync(user, isPersistent: false);
            return LoginResultDto.Success(role.Value);
        }
        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }
        public async Task<AccountResultDto> RequestPasswordResetAsync(string userName, CancellationToken cancellationToken = default)
        {
            var (user, error) = await FindResettableUserAsync(userName, WebRoles, RoleNotAllowedMessage);
            if (user is null)
                return AccountResultDto.Failure(error!);

            var sent = await SendPasswordResetAsync(
                user,
                "Restablecimiento de contraseña",
                rawToken => BuildResetEmail(user, $"{_links.ResetPasswordUrl}?token={Uri.EscapeDataString(rawToken)}"),
                cancellationToken);

            return sent
                ? AccountResultDto.Success(ResetRequestSentMessage)
                : AccountResultDto.Failure(ResetEmailFailedMessage);
        }
        public Task<AccountResultDto> ValidatePasswordResetTokenAsync(string token, CancellationToken cancellationToken = default)
        {
            return ValidateResetTokenAsync(token, cancellationToken);
        }

        #region Private method & const 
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
        private const string InactiveAccountMessage = "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
        private const string RoleNotAllowedMessage = "Este usuario no tiene permisos para acceder a la aplicación web.";
        private const string ResetRequestSentMessage = "Se ha enviado un enlace de restablecimiento de contraseña al correo electrónico registrado.";
        #endregion
    }
}