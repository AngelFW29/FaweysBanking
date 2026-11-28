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
        public AccountServiceForWebApp(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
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
        #endregion
    }
}