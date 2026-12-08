using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Users.Queries
{
    public class GetUsersQuery : IRequest<PagedResult<UserDto>>
    {
        /// <summary>Número de página que se desea consultar. Valor por defecto 1.</summary>
        public int Page { get; set; } = PaginationDefaults.DefaultPage;

        /// <summary>Cantidad de registros por página. Valor por defecto 20.</summary>
        public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;

        /// <summary>Filtra por tipo de usuario: administrador, cajero o cliente.</summary>
        public string? Role { get; set; }

        public class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
        {
            private static readonly string[] AllowedRoles = ["administrador", "cajero", "cliente"];
            public GetUsersQueryValidator()
            {
                RuleFor(u => u.Page)
                    .GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");

                RuleFor(u => u.PageSize)
                    .GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
                    .LessThanOrEqualTo(PaginationDefaults.MaxPageSize)
                    .WithMessage($"El valor máximo permitido para pageSize debe ser {PaginationDefaults.MaxPageSize}.");

                RuleFor(u => u.Role)
                    .Must(role => AllowedRoles.Contains(role!.ToLowerInvariant()))
                    .When(u => !string.IsNullOrWhiteSpace(u.Role))
                    .WithMessage("El parámetro role solo puede tener los valores administrador, cajero o cliente.");
            }
        }
        public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, PagedResult<UserDto>>
        {
            private readonly IUserService _userService;
            public GetUsersQueryHandler(IUserService userService)
            {
                _userService = userService;
            }

            public Task<PagedResult<UserDto>> Handle(GetUsersQuery query, CancellationToken cancellationToken)
            {
                Roles? role = string.IsNullOrWhiteSpace(query.Role)
                    ? null : Enum.Parse<Roles>(query.Role, ignoreCase: true);

                return _userService.GetPagedAsync(
                    new UserFilterDto { Role = role, Page = query.Page, PageSize = query.PageSize }, cancellationToken);
            }
        }
    }
}