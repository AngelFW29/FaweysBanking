using FaweysBankingApp.Core.Application.Dtos.Operations;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.HermesPay.Commands;

public sealed record ProcessPaymentCommand(int CommerceId, HermesPaymentRequest Payment) : IRequest;