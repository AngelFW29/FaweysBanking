using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Services.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Net;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserServiceForWebApi : BaseUserService, IApiUserService
    {
        private static readonly Roles[] AllowedRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];
        private readonly IdentityContext _context;
        private readonly IGenericRepository<Commerce> _commerces;
        private readonly IUnitOfWork _unitOfWork;

        public UserServiceForWebApi(IdentityContext context, UserManager<AppUser> userManager, ISavingsService savingsService,
            IUserTokenService tokenService, IEmailService emailService, IGenericRepository<Commerce> commerces, IUnitOfWork unitOfWork,
            ILogger<UserServiceForWebApi> logger)
            : base(userManager, savingsService, tokenService, emailService, logger)
        {
            _context = context;
            _commerces = commerces;
            _unitOfWork = unitOfWork;
        }

        public async Task<PagedResult<UserDto>> GetCommerceUsersPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            var commerceRole = Roles.Comercio.ToString();

            return await _context.UsersWithRoles()
                .Where(x => x.RoleName == commerceRole)
                .ToPagedDtoAsync(page, pageSize, cancellationToken);
        }
        public async Task<UserDetailDto> GetDetailAsync(string id, CancellationToken cancellationToken = default)
        {
            var item = await _context.UsersWithRoles()
                .FirstOrDefaultAsync(x => x.User.Id == id, cancellationToken)
                ?? throw new NotFoundException(UserNotFoundMessage);

            return new UserDetailDto
            {
                Id = item.User.Id,
                UserName = item.User.UserName!,
                IdCard = item.User.IdCard!,
                FirstName = item.User.FirstName,
                LastName = item.User.LastName,
                Email = item.User.Email!,
                Role = item.RoleName,
                IsActive = item.User.IsActive,
                CreatedAt = item.User.CreatedAt
            };
        }
        public async Task<UserCreatedDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default)
        {
            if (!AllowedRoles.Contains(dto.Role))
                throw new BusinessException(InvalidRoleMessage);

            await EnsureNoDuplicatesAsync(dto, cancellationToken);

            var user = await CreateUserOrThrowAsync(dto, dto.Role);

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

            await SendActivationTokenAsync(user, cancellationToken);

            return ToCreatedDto(user, dto.Role);
        }
        public async Task<CommerceUserCreatedDto> CreateCommerceUserAsync(int commerceId, CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default)
        {
            var commerce = await _commerces.GetByIdAsync(commerceId, cancellationToken)
                ?? throw new NotFoundException(CommerceNotFoundMessage);

            if (commerce.UserId is not null)
                throw new ConflictException(CommerceHasUserMessage);

            await EnsureNoDuplicatesAsync(dto, cancellationToken);

            var user = await CreateUserOrThrowAsync(dto, Roles.Comercio);

            try
            {
                commerce.UserId = user.Id;
                await _commerces.UpdateAsync(commerce, cancellationToken);
                await _unitOfWork.SaveChangesAsync();

                await SavingsService.CreatePrimaryAccountAsync(user.Id, dto.InitialAmount ?? 0m, createdByUserId, cancellationToken);
            }
            catch (Exception ex)
            {
                await UnlinkCommerceAsync(commerce, user.Id);
                await RollbackUserAsync(user, ex);
                throw;
            }

            await SendActivationTokenAsync(user, cancellationToken);

            return new CommerceUserCreatedDto
            {
                Id = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                Role = Roles.Comercio.ToString(),
                IsActive = user.IsActive,
                CommerceId = commerce.Id
            };
        }
        public async Task UpdateAsync(EditUserDto dto, string? updatedByUserId, CancellationToken cancellationToken = default)
        {
            var user = await FindUserOrThrowAsync(dto.Id);

            var conflicts = await FindUpdateConflictsAsync(dto, cancellationToken);
            if (conflicts.Count > 0)
            {
                throw new ConflictException(string.Join(" ", conflicts));
            }

            var result = await ApplyUpdateAsync(user, dto);
            if (!result.Succeeded)
            {
                throw new BusinessException(string.Join(" ", result.Errors));
            }

            if (dto.AdditionalAmount > 0)
            {
                var roles = await UserManager.GetRolesAsync(user);
                if (roles.Contains(Roles.Cliente.ToString()) || roles.Contains(Roles.Comercio.ToString()))
                {
                    await SavingsService.AddToPrimaryAccountAsync(
                        user.Id, dto.AdditionalAmount.Value, updatedByUserId, cancellationToken);
                }
            }
        }
        public async Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default)
        {
            var user = await FindUserOrThrowAsync(id);

            if (id == currentUserId)
                throw new ForbiddenException(OwnStatusMessage);

            await SetActiveAsync(user, isActive);
        }
        public async Task<UserDto?> FindByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            var item = await _context.UsersWithRoles()
                .FirstOrDefaultAsync(u => u.User.Id == id, cancellationToken);

            return item is null ? null : new UserDto
            {
                Id = item.User.Id,
                UserName = item.User.UserName!,
                IdCard = item.User.IdCard!,
                FirstName = item.User.FirstName,
                LastName = item.User.LastName,
                Email = item.User.Email!,
                Role = item.RoleName,
                IsActive = item.User.IsActive
            };
        }

        #region Private methods & const message
        private async Task EnsureNoDuplicatesAsync(CreateUserDto dto, CancellationToken cancellationToken)
        {
            var duplicates = await FindDuplicatesAsync(dto, cancellationToken);
            if (duplicates.Count > 0)
                throw new ConflictException(string.Join(" ", duplicates));
        }
        private async Task<AppUser> CreateUserOrThrowAsync(CreateUserDto dto, Roles role)
        {
            var (user, errors) = await CreateUserWithRoleAsync(dto, role);
            if (user is null)
                throw new BusinessException(string.Join(" ", errors));

            return user;
        }
        private async Task SendActivationTokenAsync(AppUser user, CancellationToken cancellationToken)
        {
            var sent = await SendActivationEmailAsync(
                user, "Token de activación de cuenta", token => BuildActivationTokenEmail(user, token), cancellationToken);

            if (!sent)
                Logger.LogWarning("The activation token email for user {UserId} could not be sent.", user.Id);
        }
        private async Task UnlinkCommerceAsync(Commerce commerce, string userId)
        {
            if (commerce.UserId != userId)
            {
                return;
            }

            try
            {
                commerce.UserId = null;
                await _commerces.UpdateAsync(commerce);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "The commerce {CommerceId} could not be unlinked after a failed user creation.", commerce.Id);
            }
        }
        private static UserCreatedDto ToCreatedDto(AppUser user, Roles role) => new()
        {
            Id = user.Id,
            UserName = user.UserName!,
            Email = user.Email!,
            Role = role.ToString(),
            IsActive = user.IsActive
        };
        private static string BuildActivationTokenEmail(AppUser user, string token)
        {
            var name = WebUtility.HtmlEncode(user.FirstName);

            return $"""
                <p>Hola {name},</p>
                <p>Su cuenta ha sido creada correctamente en Faweys Banking.</p>
                <p>Utilice el siguiente token para activar su cuenta desde el endpoint correspondiente:</p>
                <p><strong>{WebUtility.HtmlEncode(token)}</strong></p>
                <p>Si usted no esperaba la creación de esta cuenta, ignore este mensaje.</p>
                """;
        }
        private async Task<AppUser> FindUserOrThrowAsync(string id) =>
            await UserManager.FindByIdAsync(id) ?? throw new NotFoundException(UserNotFoundMessage);

        // Const messages
        private const string UserNotFoundMessage = "El usuario indicado no existe.";
        private const string CommerceNotFoundMessage = "El comercio indicado no existe.";
        private const string CommerceHasUserMessage = "El comercio ya tiene un usuario asociado.";
        private const string InvalidRoleMessage = "El campo role solo puede tener los valores Administrador, Cajero o Cliente.";
        private const string OwnStatusMessage = "No puede modificar el estado de su propia cuenta.";
        #endregion
    }
}