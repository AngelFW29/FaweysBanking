using FaweysBankingApp.Core.Application.Dtos.Operations;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.HermesPay.Queries;

public sealed record GetTransactionsQuery(int CommerceId, int Page, int Size) : IRequest<HermesTransactionsDto>;