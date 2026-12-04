using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Account.Commands
{
    public record ConfirmAccountCommand(string? Token) : IRequest;
    public class ConfirmAccountCommandValidator : AbstractValidator<ConfirmAccountCommand>
    {
        public ConfirmAccountCommandValidator()
        {
            RuleFor(t => t.Token).NotEmpty().WithMessage("El token es obligatorio.");
        }
    }
    public class ConfirmAccountCommandHandler : IRequestHandler<ConfirmAccountCommand>
    {
        private readonly IApiAccountService _accountService;

        public ConfirmAccountCommandHandler(IApiAccountService accountService)
        {
            _accountService = accountService;
        }

        public async Task Handle(ConfirmAccountCommand command, CancellationToken cancellationToken)
        {
            var result = await _accountService.ActivateAccountAsync(command.Token!, cancellationToken);
            if (!result.Succeeded) throw new BusinessException(result.Message);
        }
    }
}