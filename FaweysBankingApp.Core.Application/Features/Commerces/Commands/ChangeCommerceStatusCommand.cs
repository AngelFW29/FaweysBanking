using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace FaweysBankingApp.Core.Application.Features.Commerces.Commands
{
    public class ChangeCommerceStatusCommand : IRequest
    {
        /// <summary>Identificador del comercio.</summary>
        [JsonIgnore]
        public int Id { get; set; }
        /// <summary>Nuevo estado del comercio: true para activo, false para inactivo. </summary>
        public bool? Status { get; set; }
    }
    public class ChangeCommerceStatusCommandValidator : AbstractValidator<ChangeCommerceStatusCommand>
    {
        public ChangeCommerceStatusCommandValidator()
        {
            RuleFor(cs => cs.Status).NotNull().WithMessage("El campo status es obligatorio.");
        }
    }
    public class ChangeCommerceStatusCommandHandler : IRequestHandler<ChangeCommerceStatusCommand>
    {
        private readonly ICommerceService _commerceService;
        private readonly ICurrentUserService _currentUserService;

        public ChangeCommerceStatusCommandHandler(
            ICommerceService commerceService, ICurrentUserService currentUserService)
        {
            _commerceService = commerceService;
            _currentUserService = currentUserService;
        }

        public Task Handle(ChangeCommerceStatusCommand command, CancellationToken cancellationToken) =>
            _commerceService.ChangeStatusAsync(command.Id, command.Status!.Value, _currentUserService.UserId, cancellationToken);
    }
}