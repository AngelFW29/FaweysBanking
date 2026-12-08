using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ISavingsService
    {
        Task<PagedResult<SavingsAccountDto>> GetPagedAsync(
            SavingsAccountFilterDto filter,
            CancellationToken cancellationToken = default);
        Task<SavingsAccountDetailDto> GetDetailAsync(
            string accountNumber,
            int page,
            int pageSize = 20,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ClientSelectionDto>> GetSelectableClientsAsync(
            string? idCardFilter = null,
            CancellationToken cancellationToken = default);
        Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default);
        Task<SavingsAccountDto> CreatePrimaryAccountAsync(
            string clientId,
            decimal initialAmount,
            string? createdByUserId,
            CancellationToken cancellationToken = default);
        Task<SavingsAccountDto> CreateSecondaryAccountAsync(
            SaveSavingsAccountDto dto,
            CancellationToken cancellationToken = default);
        Task<SavingsAccountDto> ValidateCancellationAsync(
            string accountNumber,
            CancellationToken cancellationToken = default);
        Task CancelAsync(
            string accountNumber,
            CancellationToken cancellationToken = default);
        Task<SavingsAccountDto> AddToPrimaryAccountAsync(string clientId, decimal amount, string? createdByUserId, CancellationToken cancellationToken = default);
    }
}