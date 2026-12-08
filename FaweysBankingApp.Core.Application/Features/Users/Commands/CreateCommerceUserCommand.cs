using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace FaweysBankingApp.Core.Application.Features.Users.Commands
{
    public class CreateCommerceUserCommand : IRequest<CommerceUserCreatedDto>
    {
        /// <summary>Identificador del comercio (se toma de la ruta).</summary>
        [JsonIgnore]
        public int CommerceId { get; set; }

        /// <summary>Nombre del usuario de comercio.</summary>
        public string? FirstName { get; set; }

        /// <summary>Apellido del usuario de comercio.</summary>
        public string? LastName { get; set; }

        /// <summary>Cédula o identificador del usuario. Debe ser único.</summary>
        public string? Identification { get; set; }

        /// <summary>Correo electrónico del usuario. Debe ser único.</summary>
        public string? Email { get; set; }

        /// <summary>Nombre de usuario para iniciar sesión en la API. Debe ser único.</summary>
        public string? UserName { get; set; }

        /// <summary>Contraseña inicial del usuario.</summary>
        public string? Password { get; set; }

        /// <summary>Confirmación de la contraseña inicial.</summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>Balance inicial de la cuenta de ahorro principal del comercio.</summary>
        public decimal? InitialAmount { get; set; }
    }
    public class CreateCommerceUserCommandValidator : AbstractValidator<CreateCommerceUserCommand>
    {
        public CreateCommerceUserCommandValidator()
        {
            RuleFor(cc => cc.FirstName).NotEmpty().WithMessage("El campo firstName es obligatorio.");
            RuleFor(cc => cc.LastName).NotEmpty().WithMessage("El campo lastName es obligatorio.");
            RuleFor(cc => cc.Identification).NotEmpty().WithMessage("El campo identification es obligatorio.");
            RuleFor(cc => cc.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");
            RuleFor(cc => cc.Password).NotEmpty().WithMessage("El campo password es obligatorio.");
            RuleFor(cc => cc.ConfirmPassword).NotEmpty().WithMessage("El campo confirmPassword es obligatorio.");

            RuleFor(cc => cc.Email)
                .NotEmpty().WithMessage("El campo email es obligatorio.")
                .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");

            RuleFor(cc => cc.ConfirmPassword)
                .Equal(cc => cc.Password)
                .When(cc => !string.IsNullOrEmpty(cc.ConfirmPassword))
                .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");

            RuleFor(cc => cc.InitialAmount)
                .NotNull().WithMessage("El campo initialAmount es obligatorio.")
                .GreaterThanOrEqualTo(0m).WithMessage("El monto inicial no puede ser negativo.");
        }
    }
    public class CreateCommerceUserCommandHandler : IRequestHandler<CreateCommerceUserCommand, CommerceUserCreatedDto>
    {
        private readonly IApiUserService _apiUserService;
        private readonly ICurrentUserService _currentUserService;

        public CreateCommerceUserCommandHandler(IApiUserService apiUserService, ICurrentUserService currentUserService)
        {
            _apiUserService = apiUserService;
            _currentUserService = currentUserService;
        }
        public Task<CommerceUserCreatedDto> Handle(CreateCommerceUserCommand command, CancellationToken cancellationToken)
        {
            var dto = new CreateUserDto
            {
                FirstName = command.FirstName!,
                LastName = command.LastName!,
                IdCard = command.Identification!,
                Email = command.Email!,
                UserName = command.UserName!,
                Password = command.Password!,
                Role = Roles.Comercio,
                InitialAmount = command.InitialAmount
            };

            return _apiUserService.CreateCommerceUserAsync(command.CommerceId, dto, _currentUserService.UserId, cancellationToken);
        }
    }
}