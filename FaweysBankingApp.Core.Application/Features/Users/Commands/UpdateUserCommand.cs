using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace FaweysBankingApp.Core.Application.Features.Users.Commands
{
    public class UpdateUserCommand : IRequest
    {
        /// <summary>Identificador del usuario (se toma de la ruta).</summary>
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;

        /// <summary>Nombre del usuario.</summary>
        public string? FirstName { get; set; }

        /// <summary>Apellido del usuario.</summary>
        public string? LastName { get; set; }

        /// <summary>Cédula del usuario. No puede pertenecer a otro usuario.</summary>
        public string? Identification { get; set; }

        /// <summary>Correo electrónico del usuario. No puede pertenecer a otro usuario.</summary>
        public string? Email { get; set; }

        /// <summary>Nombre de usuario. No puede pertenecer a otro usuario.</summary>
        public string? UserName { get; set; }

        /// <summary>Nueva contraseña. Si no se envía o va vacía, la contraseña actual no cambia.</summary>
        public string? Password { get; set; }

        /// <summary>Confirmación de la nueva contraseña. Obligatoria solo si se envía password.</summary>
        public string? ConfirmPassword { get; set; }

        /// <summary>
        /// Monto que se suma a la cuenta principal. Solo aplica a usuarios Cliente o Comercio y no puede ser negativo.
        /// </summary>
        public decimal? AdditionalAmount { get; set; }
    }
    public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
    {
        public UpdateUserCommandValidator()
        {
            RuleFor(uu => uu.FirstName).NotEmpty().WithMessage("El campo firstName es obligatorio.");
            RuleFor(uu => uu.LastName).NotEmpty().WithMessage("El campo lastName es obligatorio.");
            RuleFor(uu => uu.Identification).NotEmpty().WithMessage("El campo identification es obligatorio.");
            RuleFor(uu => uu.UserName).NotEmpty().WithMessage("El campo userName es obligatorio.");

            RuleFor(uu => uu.Email)
                .NotEmpty().WithMessage("El campo email es obligatorio.")
                .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");

            RuleFor(uu => uu.ConfirmPassword)
                .NotEmpty()
                .When(uu => !string.IsNullOrEmpty(uu.Password))
                .WithMessage("El campo confirmPassword es obligatorio cuando se envía password.");

            RuleFor(uu => uu.ConfirmPassword)
                .Equal(uu => uu.Password)
                .When(uu => !string.IsNullOrEmpty(uu.Password) && !string.IsNullOrEmpty(uu.ConfirmPassword))
                .WithMessage("La contraseña y la confirmación de contraseña deben coincidir.");

            RuleFor(uu => uu.AdditionalAmount)
                .GreaterThanOrEqualTo(0m)
                .When(uu => uu.AdditionalAmount.HasValue)
                .WithMessage("El monto adicional no puede ser negativo.");
        }
    }
    public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand>
    {
        private readonly IApiUserService _apiUserService;
        private readonly ICurrentUserService _currentUserService;

        public UpdateUserCommandHandler(IApiUserService apiUserService, ICurrentUserService currentUserService)
        {
            _apiUserService = apiUserService;
            _currentUserService = currentUserService;
        }

        public Task Handle(UpdateUserCommand command, CancellationToken cancellationToken)
        {

            var dto = new EditUserDto
            {
                Id = command.Id,
                FirstName = command.FirstName!,
                LastName = command.LastName!,
                IdCard = command.Identification!,
                Email = command.Email!,
                UserName = command.UserName!,
                Password = string.IsNullOrEmpty(command.Password) ? null : command.Password, // check
                AdditionalAmount = command.AdditionalAmount
            };

            return _apiUserService.UpdateAsync(dto, _currentUserService.UserId, cancellationToken);
        }
    }
}