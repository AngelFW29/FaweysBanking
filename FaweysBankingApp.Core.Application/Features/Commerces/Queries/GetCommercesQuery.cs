using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Commerces.Queries
{
    public class GetCommercesQuery : IRequest<PagedResult<CommerceDto>>
    {
        /// <summary>Número de página que se desea consultar. Por defecto 1.</summary>
        public int Page { get; set; } = PaginationDefaults.DefaultPage;

        /// <summary>Cantidad de registros por página. Por defecto 20.</summary>
        public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;

        /// <summary>Estado de los comercios a consultar: activo (por defecto), inactivo o todos.</summary>
        public string Status { get; set; } = "activo";
    }
    public class GetCommercesQueryValidator : AbstractValidator<GetCommercesQuery>
    {
        private static readonly string[] AllowedStatuses = ["activo", "inactivo", "todos"];

        public GetCommercesQueryValidator()
        {
            RuleFor(c => c.Page)
                .GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");

            RuleFor(c => c.PageSize)
                .GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
                .LessThanOrEqualTo(PaginationDefaults.MaxPageSize)
                .WithMessage($"El valor máximo permitido para pageSize debe ser {PaginationDefaults.MaxPageSize}.");

            RuleFor(c => c.Status)
                .Must(status => status is not null && AllowedStatuses.Contains(status.ToLowerInvariant()))
                .WithMessage("El parámetro status solo puede tener los valores activo, inactivo o todos.");
        }
    }
    public class GetCommercesQueryHandler : IRequestHandler<GetCommercesQuery, PagedResult<CommerceDto>>
    {
        private readonly ICommerceService _commerceService;

        public GetCommercesQueryHandler(ICommerceService commerceService)
        {
            _commerceService = commerceService;
        }

        public Task<PagedResult<CommerceDto>> Handle(GetCommercesQuery query, CancellationToken cancellationToken) =>
            _commerceService.GetPagedAsync(query.Page, query.PageSize, query.Status, cancellationToken);
    }
}