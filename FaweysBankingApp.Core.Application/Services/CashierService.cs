using FaweysBankingApp.Core.Application.Dtos.Cashier;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;

namespace FaweysBankingApp.Core.Application.Services;

public class CashierService : ICashierService
{
    private readonly IGenericRepository<Transaction> _txs;
    public CashierService(IGenericRepository<Transaction> txs) => _txs = txs;

    public async Task<CashierHomeDto> GetHomeAsync(string cashierId)
    {
        var today = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);
        var list = await _txs.FindAsync(t =>
            t.ResponsibleUserId == cashierId &&
            t.CreatedAt >= today && t.CreatedAt < tomorrow &&
            t.Status == TransactionStatus.Approved);

        var payments = new[] { OperationType.CreditCardPayment, OperationType.LoanPayment };

        return new CashierHomeDto
        {
            TransactionsToday = list.Count,
            PaymentsToday = list.Count(t => payments.Contains(t.Operation)),
            DepositsToday = list.Count(t => t.Operation == OperationType.Deposit),
            WithdrawalsToday = list.Count(t => t.Operation == OperationType.Withdrawal),
        };
    }
}