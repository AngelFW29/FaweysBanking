using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Account.Commands
{
    public record class LoginCommand(string? UserName, string? Password) : IRequest<JwtResponseDto>;

    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(lg => lg.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
            RuleFor(lg => lg.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
        }
    }
    public class LoginCommandHandler : IRequestHandler<LoginCommand, JwtResponseDto>
    {
        private readonly IApiAccountService _accountService;
        public LoginCommandHandler(IApiAccountService accountService)
        {
            _accountService = accountService;
        }
        public async Task<JwtResponseDto> Handle(LoginCommand command, CancellationToken cancellationToken)
        {
            var jwt = await _accountService.LoginAsync(new LoginDto { UserName = command.UserName!, Password = command.Password! }, cancellationToken);

            return new JwtResponseDto { Jwt = jwt };
        }
    }

}