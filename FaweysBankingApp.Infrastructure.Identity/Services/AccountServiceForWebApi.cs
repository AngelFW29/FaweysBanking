using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Net;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class AccountServiceForWebApi : BaseAccountService, IApiAccountService
    {
        private static readonly Roles[] ApiRoles = [Roles.Administrador, Roles.Comercio];
        private readonly IJwtService _jwtService;
        public AccountServiceForWebApi(UserManager<AppUser> userManager, IUserTokenService tokenService,
            IEmailService emailService, IJwtService jwtService)
            : base(userManager, tokenService, emailService)
        {
            _jwtService = jwtService;
        }

        public async Task<string> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var user = await UserManager.FindByNameAsync(dto.UserName);
            if (user is null || !await UserManager.CheckPasswordAsync(user, dto.Password))
                throw new UnauthorizedException(InvalidCredentialsMessage);

            if (!user.IsActive)
                throw new UnauthorizedException(InactiveAccountMessage);

            var role = await FindAllowedRoleAsync(user, ApiRoles)
                ?? throw new ForbiddenException(RoleNotAllowedMessage);

            return _jwtService.GenerateToken(user.Id, user.UserName!, role.ToString());
        }
        public async Task RequestPasswordResetTokenAsync(string userName, CancellationToken cancellationToken = default)
        {
            var (user, error) = await FindResettableUserAsync(userName, ApiRoles, RoleNotAllowedMessage);
            if (user is null)
                throw new BusinessException(error!);

            var sent = await SendPasswordResetAsync(
                user,
                "Token de restablecimiento de contraseña",
                rawToken => BuildResetTokenEmail(user, rawToken),
                cancellationToken);

            if (!sent)
                throw new BusinessException(ResetEmailFailedMessage);
        }

        #region Private method & const
        private static string BuildResetTokenEmail(AppUser user, string token)
        {
            var name = WebUtility.HtmlEncode(user.FirstName);

            return $"""
                <p>Hola {name},</p>
                <p>Se ha generado un token para restablecer la contraseña de su cuenta.</p>
                <p>Token de restablecimiento:</p>
                <p><strong>{WebUtility.HtmlEncode(token)}</strong></p>
                <p>Utilice este token en el endpoint correspondiente para completar el cambio de contraseña.</p>
                <p>Si usted no solicitó este cambio, ignore este mensaje.</p>
                """;
        }
        private const string InactiveAccountMessage = "Su cuenta se encuentra inactiva. Debe activar su cuenta antes de iniciar sesión.";
        private const string RoleNotAllowedMessage = "Este usuario no tiene permisos para utilizar la API.";
        #endregion 
    }
}