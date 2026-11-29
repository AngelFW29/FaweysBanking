using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class AccountServiceForWebApp : IWebAccountService
    {
        private static readonly Roles[] WebRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IUserTokenService _tokenService;

        public AccountServiceForWebApp(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IUserTokenService tokenService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _tokenService = tokenService;

        }

        public async Task<LoginResultDto> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _userManager.FindByNameAsync(dto.UserName);
            if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
            {
                return LoginResultDto.Failure(InvalidCredentialsMessage);
            }

            if (!user.IsActive)
                return LoginResultDto.Failure(InactiveAccountMessage);


            var role = await GetWebRoleAsync(user);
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
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException("The account could not be activated.");

            await _tokenService.MarkAsUsedAsync(validation.TokenId!.Value, cancellationToken);
            return AccountResultDto.Success(ActivationSuccessMessage);
        }

        #region Private methods & const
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
        private const string InvalidCredentialsMessage = "Los datos de acceso son inválidos.";
        private const string InactiveAccountMessage = "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace enviado a su correo electrónico registrado para poder acceder al sistema.";
        private const string RoleNotAllowedMessage = "Este usuario no tiene permisos para acceder a la aplicación web.";
        private const string ActivationSuccessMessage = "Su cuenta ha sido activada correctamente. Ya puede iniciar sesión.";
        private const string InvalidActivationLinkMessage = "El enlace de activación no es válido.";
        private const string UsedActivationLinkMessage = "Este enlace de activación ya fue utilizado.";
        #endregion
    }
}