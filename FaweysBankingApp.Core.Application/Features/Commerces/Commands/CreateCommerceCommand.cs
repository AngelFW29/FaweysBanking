using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Commerces.Commands
{
    public class CreateCommerceCommand : IRequest<CommerceDto>
    {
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
    public class CreateCommerceCommandValidator : AbstractValidator<CreateCommerceCommand>
    {
        public CreateCommerceCommandValidator()
        {
            RuleFor(cc => cc.Name).NotEmpty().WithMessage("El nombre del comercio es obligatorio.");
            RuleFor(cc => cc.PhoneNumber).NotEmpty().WithMessage("El teléfono es obligatorio.");
            RuleFor(cc => cc.Rnc).NotEmpty().WithMessage("El RNC es obligatorio.");
                    
            RuleFor(cc => cc.Email)
                .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
                .EmailAddress().WithMessage("El correo electrónico debe tener un formato válido.");
        }
    }
    public class CreateCommerceCommandHandler : IRequestHandler<CreateCommerceCommand, CommerceDto>
    {
        private readonly ICommerceService _commerceService;
        private readonly ICurrentUserService _currentUserService;

        public CreateCommerceCommandHandler(ICommerceService commerceService, ICurrentUserService currentUserService)
        {
            _commerceService = commerceService;
            _currentUserService = currentUserService;
        }
        public Task<CommerceDto> Handle(CreateCommerceCommand command, CancellationToken cancellationToken) =>
            _commerceService.CreateAsync(
                new SaveCommerceDto
                {
                    Name = command.Name!,
                    Description = command.Description,
                    Email = command.Email!,
                    PhoneNumber = command.PhoneNumber!,
                    Rnc = command.Rnc!
                },
                _currentUserService.UserId,
                cancellationToken);
    }
}