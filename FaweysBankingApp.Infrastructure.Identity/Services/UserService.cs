using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using FaweysBankingApp.Infrastructure.Identity.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserService : IUserService
    {
        private readonly IdentityContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly ISavingsService _savingsService;
        private readonly IUserTokenService _tokenService;
        private readonly IEmailService _emailService;
        private readonly AppLinksSettings _links;
        private readonly ILogger<UserService> _logger;
        private static readonly Roles[] WebRoles = [Roles.Administrador, Roles.Cajero, Roles.Cliente];

        public UserService(IdentityContext context, UserManager<AppUser> userManager,
            ISavingsService savingsService, IUserTokenService tokenService, IEmailService emailService,
            IOptions<AppLinksSettings> links, ILogger<UserService> logger)
        {
            _context = context;
            _userManager = userManager;
            _savingsService = savingsService;
            _tokenService = tokenService;
            _emailService = emailService;
            _links = links.Value;
            _logger = logger;
        }

        public async Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter, CancellationToken cancellationToken = default)
        {
            var page = Math.Max(filter.Page, PaginationDefaults.DefaultPage);
            var pageSize = Math.Clamp(filter.PageSize, 1, PaginationDefaults.MaxPageSize);
            var commerceRole = Roles.Comercio.ToString();

            var query = from user in _context.Users
                        join userRole in _context.UserRoles on user.Id equals userRole.UserId
                        join role in _context.Roles on userRole.RoleId equals role.Id
                        where role.Name != commerceRole
                        select new { User = user, RoleName = role.Name };

            if (filter.Role.HasValue)
            {
                var roleName = filter.Role.Value.ToString();
                query = query.Where(x => x.RoleName == roleName);
            }

            var totalRecords = await query.CountAsync(cancellationToken);

            var data = await query
                .OrderByDescending(x => x.User.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserDto
                {
                    Id = u.User.Id,
                    UserName = u.User.UserName!,
                    IdCard = u.User.IdCard!, //Ojo
                    FirstName = u.User.FirstName,
                    LastName = u.User.LastName,
                    Email = u.User.Email!,
                    Role = u.RoleName!,
                    IsActive = u.User.IsActive
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<UserDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };

        }
        public async Task<UserOperationResultDto> CreateAsync(CreateUserDto dto, string? createdByUserId, CancellationToken cancellationToken = default)
        {
            var errors = await ValidateNewUserAsync(dto, cancellationToken);
            if (errors.Count > 0)
            {
                return UserOperationResultDto.Failure(errors);
            }

            var user = new AppUser
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                IdCard = dto.IdCard,
                Email = dto.Email,
                UserName = dto.UserName,
                IsActive = false
            };

            var createResult = await _userManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return UserOperationResultDto.Failure(createResult.Errors.Select(e => e.Description));
            }

            try
            {
                await AssignRoleAsync(user, dto.Role);

                if (dto.Role == Roles.Cliente)
                {
                    await _savingsService.CreatePrimaryAccountAsync(
                        user.Id, dto.InitialAmount ?? 0m, createdByUserId, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "User '{UserName}' creation failed after the user was saved. Rolling back.", user.UserName);
                await _userManager.DeleteAsync(user);
                throw;
            }

            var emailSent = await SendActivationEmailAsync(user, cancellationToken);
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

            var errors = await ValidateUpdatedUserAsync(dto, cancellationToken);
            if (errors.Count > 0)
                return UserOperationResultDto.Failure(errors);

            if (!string.IsNullOrEmpty(dto.Password))
            {
                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passwordResult = await _userManager.ResetPasswordAsync(user, resetToken, dto.Password);
                if (!passwordResult.Succeeded)
                {
                    return UserOperationResultDto.Failure(passwordResult.Errors.Select(e => e.Description));
                }
            }

            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.IdCard = dto.IdCard;
            user.Email = dto.Email;
            user.UserName = dto.UserName;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
                return UserOperationResultDto.Failure(updateResult.Errors.Select(e => e.Description));

            if (dto.AdditionalAmount > 0 && await _userManager.IsInRoleAsync(user, Roles.Cliente.ToString()))
                await _savingsService.AddToPrimaryAccountAsync(user.Id, dto.AdditionalAmount.Value, currentUserId, cancellationToken);

            return UserOperationResultDto.Success();
        }
        public async Task SetStatusAsync(string id, bool isActive, string? currentUserId, CancellationToken cancellationToken = default)
        {
            EnsureNotCurrentUser(id, currentUserId, OwnStatusMessage);
            var user = await FindManageableUserAsync(id);

            user.IsActive = isActive;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException($"El estado '{user.UserName}' no pude ser actualizado.");
        }

        #region Private methods & const
        private async Task<List<string>> ValidateNewUserAsync(CreateUserDto dto, CancellationToken cancellationToken)
        {
            var errors = new List<string>();

            if (await _userManager.Users.AnyAsync(u => u.IdCard == dto.IdCard, cancellationToken))
            {
                errors.Add(DuplicateIdentificationMessage);
            }

            if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            {
                errors.Add(DuplicateEmailMessage);
            }

            if (await _userManager.FindByNameAsync(dto.UserName) is not null)
            {
                errors.Add(DuplicateUserNameMessage);
            }

            if (!WebRoles.Contains(dto.Role))
            {
                errors.Add(InvalidRoleMessage);
            }

            if (dto.Role == Roles.Cliente && dto.InitialAmount < 0)
            {
                errors.Add(NegativeAmountMessage);
            }

            return errors;
        }
        private async Task AssignRoleAsync(AppUser user, Roles role)
        {
            var result = await _userManager.AddToRoleAsync(user, role.ToString());
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"The role could not be assigned to '{user.UserName}'.");
            }
        }
        private async Task<bool> SendActivationEmailAsync(AppUser user, CancellationToken cancellationToken)
        {
            var rawToken = await _tokenService.CreateAsync(user.Id, TokenType.Activation, null, cancellationToken);
            var link = $"{_links.ActivationUrl}?token={Uri.EscapeDataString(rawToken)}";

            return await _emailService.SendAsync(
                user.Email!, "Activación de cuenta", BuildActivationEmail(user, link), cancellationToken);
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
            var user = await _userManager.FindByIdAsync(id);
            if (user is null || await _userManager.IsInRoleAsync(user, Roles.Comercio.ToString()))
                throw new NotFoundException(UserNotFoundMessage);

            return user;
        }
        private async Task<UserDto> GetManageableUserDtoAsync(string id)
        {
            var user = await FindManageableUserAsync(id);
            var role = (await _userManager.GetRolesAsync(user)).First();

            return new UserDto
            {
                Id = user.Id,
                UserName = user.UserName!,
                IdCard = user.IdCard!, //Ojo con !
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email!,
                Role = role,
                IsActive = user.IsActive
            };
        }
        private async Task<List<string>> ValidateUpdatedUserAsync(EditUserDto dto, CancellationToken cancellationToken)
        {
            var errors = new List<string>();

            if (await _userManager.Users.AnyAsync(u => u.Id != dto.Id && u.IdCard == dto.IdCard, cancellationToken))
                errors.Add(OtherIdentificationMessage);

            var userByEmail = await _userManager.FindByEmailAsync(dto.Email);
            if (userByEmail is not null && userByEmail.Id != dto.Id)
                errors.Add(OtherEmailMessage);

            var userByName = await _userManager.FindByNameAsync(dto.UserName);
            if (userByName is not null && userByName.Id != dto.Id)
                errors.Add(OtherUserNameMessage);

            if (dto.AdditionalAmount < 0)
                errors.Add(NegativeAdditionalAmountMessage);

            return errors;
        }

        // Const
        private const string DuplicateIdentificationMessage = "Ya existe un usuario registrado con esta cédula.";
        private const string DuplicateEmailMessage = "Ya existe un usuario registrado con este correo electrónico.";
        private const string DuplicateUserNameMessage = "Ya existe un usuario registrado con este nombre de usuario.";
        private const string InvalidRoleMessage = "El tipo de usuario debe ser Administrador, Cajero o Cliente.";
        private const string NegativeAmountMessage = "El monto inicial no puede ser negativo.";
        private const string ActivationEmailFailedMessage = "No fue posible enviar el correo de activación. Intente nuevamente más tarde.";

        private const string UserNotFoundMessage = "El usuario seleccionado no existe.";
        private const string OwnEditMessage = "No puede editar su propia cuenta desde este módulo.";
        private const string OwnStatusMessage = "No puede modificar el estado de su propia cuenta.";
        private const string OtherIdentificationMessage = "Ya existe otro usuario registrado con esta cédula.";
        private const string OtherEmailMessage = "Ya existe otro usuario registrado con este correo electrónico.";
        private const string OtherUserNameMessage = "Ya existe otro usuario registrado con este nombre de usuario.";
        private const string NegativeAdditionalAmountMessage = "El monto adicional no puede ser negativo.";
        #endregion
    }
}