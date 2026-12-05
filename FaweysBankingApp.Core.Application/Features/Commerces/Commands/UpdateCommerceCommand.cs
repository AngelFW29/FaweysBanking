using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace FaweysBankingApp.Core.Application.Features.Commerces.Commands
{
    public class UpdateCommerceCommand : IRequest
    {
        /// <summary>Identificador del comercio.</summary>
        [JsonIgnore]
        public int Id { get; set; }

        /// <summary>Nombre comercial del comercio.</summary>
        public string? Name { get; set; }

        /// <summary>Descripción general del comercio (opcional).</summary>
        public string? Description { get; set; }

        /// <summary>Correo electrónico de contacto. No puede pertenecer a otro comercio.</summary>
        public string? Email { get; set; }

        /// <summary>Número telefónico del comercio.</summary>
        public string? PhoneNumber { get; set; }

        /// <summary>Identificador fiscal (RNC). No puede pertenecer a otro comercio.</summary>
        public string? Rnc { get; set; }
    }
    public class UpdateCommerceCommandValidator : AbstractValidator<UpdateCommerceCommand>
    {
        public UpdateCommerceCommandValidator()
        {
            RuleFor(up => up.Name).NotEmpty().WithMessage("El nombre del comercio es obligatorio.");
            RuleFor(up => up.PhoneNumber).NotEmpty().WithMessage("El teléfono es obligatorio.");
            RuleFor(up => up.Rnc).NotEmpty().WithMessage("El RNC es obligatorio.");
                    
            RuleFor(up => up.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        }
    }
    public class UpdateCommerceCommandHandler : IRequestHandler<UpdateCommerceCommand>
    {
        private readonly ICommerceService _commerceService;
        public UpdateCommerceCommandHandler(ICommerceService commerceService)
        {
            _commerceService = commerceService;
        }

        public Task Handle(UpdateCommerceCommand command, CancellationToken cancellationToken) =>
            _commerceService.UpdateAsync(
                command.Id,
                new SaveCommerceDto
                {
                    Name = command.Name!,
                    Description = command.Description,
                    Email = command.Email!,
                    PhoneNumber = command.PhoneNumber!,
                    Rnc = command.Rnc!
                },
                cancellationToken);
    }
}