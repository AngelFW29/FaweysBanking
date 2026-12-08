using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Account.Commands
{
    public record GetResetTokenCommand(string? UserName) : IRequest;

    public class GetResetTokenCommandValidator : AbstractValidator<GetResetTokenCommand>
    {
        public GetResetTokenCommandValidator()
        {
            RuleFor(u => u.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
        }
    }
    public class GetResetTokenCommandHandler : IRequestHandler<GetResetTokenCommand>
    {
        private readonly IApiAccountService _accountService;
        public GetResetTokenCommandHandler(IApiAccountService accountService)
        {
            _accountService = accountService;
        }

        public Task Handle(GetResetTokenCommand command, CancellationToken cancellationToken) =>
            _accountService.RequestPasswordResetTokenAsync(command.UserName!, cancellationToken);
    }
}