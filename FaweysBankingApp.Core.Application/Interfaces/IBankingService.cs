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

    // Pago a tarjeta (cajero y cliente)
    Task<PreviewDto> PreviewPayCardAsync(PayCardRequest r);   
    Task<OpResult> PayCardAsync(PayCardRequest r);         

    // Transferencias
    Task<PreviewDto> PreviewTransferAsync(TransferRequest r);
    Task<OpResult> TransferAsync(TransferRequest r);
}