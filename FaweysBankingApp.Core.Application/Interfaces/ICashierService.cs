using FaweysBankingApp.Core.Application.Dtos.Cashier;

namespace FaweysBankingApp.Core.Application.Interfaces;

public interface ICashierService
{
    Task<CashierHomeDto> GetHomeAsync(string cashierId);
}