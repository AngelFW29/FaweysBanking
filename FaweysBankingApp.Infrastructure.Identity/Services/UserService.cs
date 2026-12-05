using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services.Extensions;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserService : BaseUserService, IUserService
    {
        private readonly IdentityContext _context;
        private readonly AppLinksSettings _links;
        private static readonly Roles[] WebRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];

        public UserService(IdentityContext context, UserManager<AppUser> userManager, ISavingsService savingsService, IUserTokenService tokenService,
            IEmailService emailService, IOptions<AppLinksSettings> links, ILogger<UserService> logger)
            : base(userManager, savingsService, tokenService, emailService, logger)

        {
            _context = context;
            _links = links.Value;
        }

        public async Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter, CancellationToken cancellationToken = default)
        {
            var page = Math.Max(filter.Page, PaginationDefaults.DefaultPage);
            var pageSize = Math.Clamp(filter.PageSize, 1, PaginationDefaults.MaxPageSize);
            var commerceRole = Roles.Comercio.ToString();

            var query = _context.UsersWithRoles().Where(u => u.RoleName != commerceRole);

            if (filter.Role.HasValue)
            {
                var roleName = filter.Role.Value.ToString();
                query = query.Where(u => u.RoleName == roleName);
            }

            return await query.ToPagedDtoAsync(page, pageSize, cancellationToken);

        }
        public async Task<UserOperationResultDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default)
        {
            var errors = await ValidateNewUserAsync(dto, cancellationToken);
            if (errors.Count > 0)
                return UserOperationResultDto.Failure(errors);

            var (user, createErrors) = await CreateUserWithRoleAsync(dto, dto.Role);
            if (user is null)
                return UserOperationResultDto.Failure(createErrors);

            if (dto.Role == Roles.Cliente)
            {
                try
                {
                    await SavingsService.CreatePrimaryAccountAsync(
                        user.Id, dto.InitialAmount ?? 0m, createdByUserId, cancellationToken);
                }
                catch (Exception ex)
                {
                    await RollbackUserAsync(user, ex);
                    throw;
                }
            }

            var emailSent = await SendActivationEmailAsync(
                user,
                "Activación de cuenta",
                token => BuildActivationEmail(user, $"{_links.ActivationUrl}?token={Uri.EscapeDataString(token)}"),
                cancellationToken);

            return UserOperationResultDto.Success(emailSent ? null : ActivationEmailFailedMessage);
        }
        public async Task<UserDto> GetForEditAsync(string id, string? currentUserId, CancellationToken cancellationToken = default)
        {
            EnsureNotCurrentUser(id, currentUserId, OwnEditMessage);
            return await GetManageableUserDtoAsync(id);
        }
        public async Task<UserDto> GetForStatusChangeAsync(string id, string? currentUserId, CancellationToken cancellationToken = default)
        {
            EnsureNotCurrentUser(id, currentUserId, OwnStatusMessage);
            return await GetManageableUserDtoAsync(id);
        }
        public async Task<UserOperationResultDto> UpdateAsync(EditUserDto dto, string? currentUserId, CancellationToken cancellationToken = default)
        {
            EnsureNotCurrentUser(dto.Id, currentUserId, OwnEditMessage);
            var user = await FindManageableUserAsync(dto.Id);

            var errors = await FindUpdateConflictsAsync(dto, cancellationToken);
            if (dto.AdditionalAmount < 0)
                errors.Add(NegativeAdditionalAmountMessage);

            if (errors.Count > 0)
                return UserOperationResultDto.Failure(errors);

            var result = await ApplyUpdateAsync(user, dto);
            if (!result.Succeeded)
                return result;

            if (dto.AdditionalAmount > 0 && await UserManager.IsInRoleAsync(user, Roles.Cliente.ToString()))
                await SavingsService.AddToPrimaryAccountAsync(user.Id, dto.AdditionalAmount.Value, currentUserId, cancellationToken);

            return UserOperationResultDto.Success();
        }
        public async Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default)
        {
            EnsureNotCurrentUser(id, currentUserId, OwnStatusMessage);
            var user = await FindManageableUserAsync(id);

            await SetActiveAsync(user, isActive);
        }

        #region Private methods & const messages
        private async Task<List<string>> ValidateNewUserAsync(CreateUserDto dto, CancellationToken cancellationToken)
        {
            var errors = await FindDuplicatesAsync(dto, cancellationToken);

            if (!WebRoles.Contains(dto.Role))
                errors.Add(InvalidRoleMessage);

            if (dto.Role == Roles.Cliente && dto.InitialAmount < 0)
                errors.Add(NegativeAmountMessage);

            return errors;
        }
        private static string BuildActivationEmail(AppUser user, string link)
        {
            var name = WebUtility.HtmlEncode(user.FirstName);
            var safeLink = WebUtility.HtmlEncode(link);

            return $"""
                <p>Hola {name},</p>
                <p>Su cuenta ha sido creada correctamente en Faweys Banking.</p>
                <p>Para activar su usuario, haga clic en el siguiente enlace:</p>
                <p><a href="{safeLink}">Activar cuenta</a></p>
                <p>Si usted no esperaba la creación de esta cuenta, ignore este mensaje.</p>
                """;
        }
        private static void EnsureNotCurrentUser(string id, string? currentUserId, string message)
        {
            if (id == currentUserId) throw new BusinessException(message);
        }
        private async Task<AppUser> FindManageableUserAsync(string id)
        {
            var user = await UserManager.FindByIdAsync(id);
            if (user is null || await UserManager.IsInRoleAsync(user, Roles.Comercio.ToString()))
                throw new NotFoundException(UserNotFoundMessage);

            return user;
        }
        private async Task<UserDto> GetManageableUserDtoAsync(string id)
        {
            var user = await FindManageableUserAsync(id);
            var role = (await UserManager.GetRolesAsync(user)).First();

            return new UserDto
            {
                Id = user.Id,
                UserName = user.UserName!,
                IdCard = user.IdCard!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                Role = role,
                IsActive = user.IsActive
            };
        }        

        // Const messages
        private const string InvalidRoleMessage = "El tipo de usuario debe ser Administrador, Cajero o Cliente.";
        private const string NegativeAmountMessage = "El monto inicial no puede ser negativo.";
        private const string UserNotFoundMessage = "El usuario seleccionado no existe.";
        private const string OwnEditMessage = "No puede editar su propia cuenta desde este módulo.";
        private const string OwnStatusMessage = "No puede modificar el estado de su propia cuenta.";
        private const string NegativeAdditionalAmountMessage = "El monto adicional no puede ser negativo.";
        #endregion
    }
}