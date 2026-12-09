using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Interfaces;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.HermesPay.Queries;

public sealed class GetTransactionsQueryHandler : IRequestHandler<GetTransactionsQuery, HermesTransactionsDto>
{
    private readonly IPaymentService _paymentService;
    public GetTransactionsQueryHandler(IPaymentService paymentService) => _paymentService = paymentService;

    public Task<HermesTransactionsDto> Handle(GetTransactionsQuery request, CancellationToken cancellationToken)
        => _paymentService.GetTransactionsAsync(request.CommerceId, request.Page, request.PageSize);
}