using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace FaweysBankingApp.Core.Application.Features.Users.Commands
{
    public class ChangeUserStatusCommand : IRequest
    {
        /// <summary>Identificador del usuario (se toma de la ruta).</summary>
        [JsonIgnore]
        public string Id { get; set; } = string.Empty;

        /// <summary>Nuevo estado del usuario: true para activo, false para inactivo.</summary>
        public bool? Status { get; set; }
    }
    public class ChangeUserStatusCommandValidator : AbstractValidator<ChangeUserStatusCommand>
    {
        public ChangeUserStatusCommandValidator()
        {
            RuleFor(cu => cu.Status).NotNull().WithMessage("El campo status es obligatorio.");
        }
    }
    public class ChangeUserStatusCommandHandler : IRequestHandler<ChangeUserStatusCommand>
    {
        private readonly IApiUserService _apiUserService;
        private readonly ICurrentUserService _currentUserService;

        public ChangeUserStatusCommandHandler(IApiUserService apiUserService, ICurrentUserService currentUserService)
        {
            _apiUserService = apiUserService;
            _currentUserService = currentUserService;
        }

        public Task Handle(ChangeUserStatusCommand command, CancellationToken cancellationToken) =>
            _apiUserService.SetStatusAsync(command.Id, command.Status!.Value, _currentUserService.UserId, cancellationToken);
    }
}