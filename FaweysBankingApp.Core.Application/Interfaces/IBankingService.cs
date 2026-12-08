using FaweysBankingApp.Core.Application.Dtos.Operations;

namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IBankingService
{
    // Depósito
    Task<PreviewDto> PreviewDepositAsync(CashierAccountRequest r);
    Task<OpResult> DepositAsync(CashierAccountRequest r);

    // Retiro
    Task<PreviewDto> PreviewWithdrawAsync(CashierAccountRequest r);
    Task<OpResult> WithdrawAsync(CashierAccountRequest r);

    // Pago a tarjeta
    Task<PreviewDto> PreviewPayCardAsync(PayCardRequest r);
    Task<OpResult> PayCardAsync(PayCardRequest r);

    // Pago a préstamo
    Task<PreviewDto> PreviewPayLoanAsync(PayLoanRequest r);  
    Task<OpResult> PayLoanAsync(PayLoanRequest r);

    // Transferencias
    Task<PreviewDto> PreviewTransferAsync(TransferRequest r);
    Task<OpResult> TransferAsync(TransferRequest r);

    Task<OpResult> CashAdvanceAsync(CashAdvanceRequest r);
}