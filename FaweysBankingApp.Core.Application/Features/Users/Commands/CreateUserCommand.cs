using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Users.Commands
{
    public class CreateUserCommand : IRequest<UserCreatedDto>
    {
        /// <summary>Nombre del usuario.</summary>
        public string? FirstName { get; set; }

        /// <summary>Apellido del usuario.</summary>
        public string? LastName { get; set; }

        /// <summary>Cédula del usuario. Debe ser única.</summary>
        public string? Identification { get; set; }

        /// <summary>Correo electrónico del usuario. Debe ser único.</summary>
        public string? Email { get; set; }

        /// <summary>Nombre de usuario para iniciar sesión. Debe ser único.</summary>
        public string? UserName { get; set; }

        /// <summary>Contraseña inicial del usuario.</summary>
        public string? Password { get; set; }

        /// <summary>Confirmación de la contraseña inicial.</summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>Rol del usuario: Administrador, Cajero o Cliente.</summary>
        public string? Role { get; set; }

        /// <summary>Monto inicial de la cuenta principal. Solo aplica a usuarios Cliente.</summary>
        public decimal? InitialAmount { get; set; }
    }
    public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
    {
        private static readonly string[] AllowedRoles = ["administrador", "cajero", "cliente"];
        public CreateUserCommandValidator()
        {
            RuleFor(cu => cu.FirstName).NotEmpty().WithMessage("El campo firstName es obligatorio.");
            RuleFor(cu => cu.LastName).NotEmpty().WithMessage("El campo lastName es obligatorio.");
            RuleFor(cu => cu.Identification).NotEmpty().WithMessage("El campo identification es obligatorio.");
            RuleFor(cu => cu.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
            RuleFor(cu => cu.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
            RuleFor(cu => cu.ConfirmPassword).NotEmpty().WithMessage("El campo confirmPassword es obligatorio.");
            RuleFor(cu => cu.Role).NotEmpty().WithMessage("El campo role es obligatorio.");

            RuleFor(cu => cu.Email)
                .NotEmpty().WithMessage("El campo email es obligatorio.")
                .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");

            RuleFor(cu => cu.ConfirmPassword)
                .Equal(cu => cu.Password)
                .When(cu => !string.IsNullOrEmpty(cu.ConfirmPassword))
                .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");

            RuleFor(cu => cu.Role)
                .Must(role => AllowedRoles.Contains(role!.ToLowerInvariant()))
                .When(cu => !string.IsNullOrWhiteSpace(cu.Role))
                .WithMessage("El campo role solo puede tener los valores Administrador, Cajero o Cliente.");

            RuleFor(cu => cu.InitialAmount)
                .GreaterThanOrEqualTo(0m)
                .When(cu => cu.InitialAmount.HasValue)
                .WithMessage("El monto inicial no puede ser negativo.");
        }
    }
    public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserCreatedDto>
    {
        private readonly IApiUserService _apiUserService;
        private readonly ICurrentUserService _currentUserService;

        public CreateUserCommandHandler(IApiUserService apiUserService, ICurrentUserService currentUserService)
        {
            _apiUserService = apiUserService;
            _currentUserService = currentUserService;
        }

        public Task<UserCreatedDto> Handle(CreateUserCommand command, CancellationToken cancellationToken)
        {
            var dto = new CreateUserDto
            {
                FirstName = command.FirstName!,
                LastName = command.LastName!,
                IdCard = command.Identification!,
                Email = command.Email!,
                UserName = command.UserName!,
                Password = command.Password!,
                Role = Enum.Parse<Roles>(command.Role!, ignoreCase: true),
                InitialAmount = command.InitialAmount
            };

            return _apiUserService.CreateAsync(dto, _currentUserService.UserId, cancellationToken);
        }
    }
}