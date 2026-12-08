using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Interfaces;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Commerces.Queries
{
    public record GetCommerceByIdQuery(int Id) : IRequest<CommerceDetailDto>;
    public class GetCommerceByIdQueryHandler : IRequestHandler<GetCommerceByIdQuery, CommerceDetailDto>
    {
        private readonly ICommerceService _commerceService;
        public GetCommerceByIdQueryHandler(ICommerceService commerceService)
        {
            _commerceService = commerceService;
        }
        public Task<CommerceDetailDto> Handle(GetCommerceByIdQuery query, CancellationToken cancellationToken) =>
            _commerceService.GetDetailAsync(query.Id, cancellationToken);
    }
}