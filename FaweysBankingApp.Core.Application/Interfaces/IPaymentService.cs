using FaweysBankingApp.Core.Application.Dtos.Operations;

namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IPaymentService
{
    Task ProcessPaymentAsync(int commerceId, HermesPaymentRequest request);
    Task<HermesTransactionsDto> GetTransactionsAsync(int commerceId, int page, int pageSize);
}