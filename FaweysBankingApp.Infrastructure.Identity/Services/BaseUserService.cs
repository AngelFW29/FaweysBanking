using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public abstract class BaseUserService
    {
        protected readonly UserManager<AppUser> UserManager;
        protected readonly ISavingsService SavingsService;
        protected readonly IUserTokenService TokenService;
        protected readonly IEmailService EmailService;
        protected readonly ILogger Logger;
        protected BaseUserService(UserManager<AppUser> userManager, ISavingsService savingsService, IUserTokenService tokenService, IEmailService emailService, ILogger logger)
        {
            UserManager = userManager;
            SavingsService = savingsService;
            TokenService = tokenService;
            EmailService = emailService;
            Logger = logger;
        }

        protected async Task<List<string>> FindDuplicatesAsync(CreateUserDto dto, CancellationToken cancellationToken)
        {
            var errors = new List<string>();

            if (await UserManager.Users.AnyAsync(u => u.IdCard == dto.IdCard, cancellationToken))
                errors.Add(DuplicateIdentificationMessage);

            if (await UserManager.FindByEmailAsync(dto.Email) is not null)
                errors.Add(DuplicateEmailMessage);

            if (await UserManager.FindByNameAsync(dto.UserName) is not null)
                errors.Add(DuplicateUserNameMessage);

            return errors;
        }
        protected async Task<(AppUser? User, IReadOnlyList<string> Errors)> CreateUserWithRoleAsync(CreateUserDto dto, Roles role)
        {
            var user = new AppUser
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                IdCard = dto.IdCard,
                Email = dto.Email,
                UserName = dto.UserName,
                IsActive = false
            };

            var createResult = await UserManager.CreateAsync(user, dto.Password);
            if (!createResult.Succeeded)
            {
                return (null, createResult.Errors.Select(e => e.Description).ToList());
            }

            try
            {
                var roleResult = await UserManager.AddToRoleAsync(user, role.ToString());
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException($"The role could not be assigned to '{user.UserName}'.");
                }
            }
            catch (Exception ex)
            {
                await RollbackUserAsync(user, ex);
                throw;
            }

            return (user, []);
        }
        protected async Task RollbackUserAsync(AppUser user, Exception cause)
        {
            Logger.LogError(cause, "User '{UserName}' creation failed after the user was saved. Rolling back.", user.UserName);
            await UserManager.DeleteAsync(user);
        }
        protected async Task<bool> SendActivationEmailAsync(AppUser user, string subject, Func<string, string> buildBody, CancellationToken cancellationToken)
        {
            var rawToken = await TokenService.CreateAsync(user.Id, TokenType.Activation, null, cancellationToken);
            return await EmailService.SendAsync(user.Email!, subject, buildBody(rawToken), cancellationToken);
        }
        protected async Task<List<string>> FindUpdateConflictsAsync(EditUserDto dto, CancellationToken cancellationToken)
        {
            var errors = new List<string>();

            if (await UserManager.Users.AnyAsync(u => u.Id != dto.Id && u.IdCard == dto.IdCard, cancellationToken))
                errors.Add(OtherIdentificationMessage);

            var userByEmail = await UserManager.FindByEmailAsync(dto.Email);
            if (userByEmail is not null && userByEmail.Id != dto.Id)
                errors.Add(OtherEmailMessage);

            var userByName = await UserManager.FindByNameAsync(dto.UserName);
            if (userByName is not null && userByName.Id != dto.Id)
                errors.Add(OtherUserNameMessage);

            return errors;
        }
        protected async Task<UserOperationResultDto> ApplyUpdateAsync(AppUser user, EditUserDto dto)
        {
            if (!string.IsNullOrEmpty(dto.Password))
            {
                var resetToken = await UserManager.GeneratePasswordResetTokenAsync(user);
                var passwordResult = await UserManager.ResetPasswordAsync(user, resetToken, dto.Password);
                if (!passwordResult.Succeeded)
                    return UserOperationResultDto.Failure(passwordResult.Errors.Select(e => e.Description));
            }

            user.FirstName = dto.FirstName;
            user.LastName = dto.LastName;
            user.IdCard = dto.IdCard;
            user.Email = dto.Email;
            user.UserName = dto.UserName;

            var updateResult = await UserManager.UpdateAsync(user);
            return updateResult.Succeeded
                ? UserOperationResultDto.Success()
                : UserOperationResultDto.Failure(updateResult.Errors.Select(e => e.Description));
        }
        protected async Task SetActiveAsync(AppUser user, bool isActive)
        {
            user.IsActive = isActive;
            var result = await UserManager.UpdateAsync(user);
            if (!result.Succeeded)
                throw new InvalidOperationException($"El estado de '{user.UserName}' no pudo ser actualizado.");
        }

        #region Private method & const message
        protected const string DuplicateIdentificationMessage = "Ya existe un usuario registrado con esta cédula.";
        protected const string DuplicateEmailMessage = "Ya existe un usuario registrado con este correo electrónico.";
        protected const string DuplicateUserNameMessage = "Ya existe un usuario registrado con este nombre de usuario.";
        protected const string ActivationEmailFailedMessage = "No fue posible enviar el correo de activación. Intente nuevamente más tarde.";
        protected const string OtherIdentificationMessage = "Ya existe otro usuario registrado con esta cédula.";
        protected const string OtherEmailMessage = "Ya existe otro usuario registrado con este correo electrónico.";
        protected const string OtherUserNameMessage = "Ya existe otro usuario registrado con este nombre de usuario.";
        #endregion
    }
}
