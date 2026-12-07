using FaweysBankingApp.Core.Application.Interfaces;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.HermesPay.Commands;

public sealed class ProcessPaymentCommandHandler : IRequestHandler<ProcessPaymentCommand>
{
    private readonly IPaymentService _paymentService;
    public ProcessPaymentCommandHandler(IPaymentService paymentService) => _paymentService = paymentService;

    public Task Handle(ProcessPaymentCommand request, CancellationToken cancellationToken)
        => _paymentService.ProcessPaymentAsync(request.CommerceId, request.Payment);
}