using FaweysBankingApp.Core.Application.Dtos.Operations;

namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IBankingService
{
    // Depósito (cajero)
    Task<PreviewDto> PreviewDepositAsync(CashierAccountRequest r);
    Task<OpResult> DepositAsync(CashierAccountRequest r);

    // Retiro (cajero)
    Task<PreviewDto> PreviewWithdrawAsync(CashierAccountRequest r);
    Task<OpResult> WithdrawAsync(CashierAccountRequest r);

    // Transferencias (cliente y cajero)
    Task<PreviewDto> PreviewTransferAsync(TransferRequest r);
    Task<OpResult> TransferAsync(TransferRequest r);
}