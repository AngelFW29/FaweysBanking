using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Account.Commands
{
    public record ResetPasswordCommand(string? UserId, string? Token, string? Password, string? ConfirmPassword) : IRequest;
    public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
    {
        public ResetPasswordCommandValidator()
        {
            RuleFor(rp => rp.UserId).NotEmpty().WithMessage("El campo userId es obligatorio.");
            RuleFor(rp => rp.Token).NotEmpty().WithMessage("El campo token es obligatorio.");
            RuleFor(rp => rp.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
            RuleFor(rp => rp.ConfirmPassword).NotEmpty().WithMessage("El campo confirmPassword es obligatorio.");
            RuleFor(rp => rp.ConfirmPassword)
                .Equal(rp => rp.Password)
                .When(rp => !string.IsNullOrEmpty(rp.ConfirmPassword))
                .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");
        }
    }
    public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand>
    {
        private readonly IApiAccountService _accountService;
        public ResetPasswordCommandHandler(IApiAccountService accountService)
        {
            _accountService = accountService;
        }
        public async Task Handle(ResetPasswordCommand command, CancellationToken cancellationToken)
        {
            var result = await _accountService.ResetPasswordAsync(
                new ResetPasswordDto
                {
                    UserId = command.UserId,
                    Token = command.Token!,
                    Password = command.Password!
                },
                cancellationToken);

            if (!result.Succeeded)
            {
                throw new BusinessException(result.Message);
            }
        }
    }
}