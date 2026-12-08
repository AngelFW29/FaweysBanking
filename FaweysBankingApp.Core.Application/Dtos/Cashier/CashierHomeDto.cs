namespace FaweysBankingApp.Core.Application.Dtos.Cashier;

public class CashierHomeDto
{
    public int TransactionsToday { get; set; }
    public int PaymentsToday { get; set; }
    public int DepositsToday { get; set; }
    public int WithdrawalsToday { get; set; }
}