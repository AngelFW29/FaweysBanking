using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ICardService
    {
        Task<PagedResult<CreditCardDto>> GetPagedAsync(
            CardFilterDto filter,
            CancellationToken cancellationToken = default);

        Task<CardClientSelectionDto> GetClientSelectionAsync(
            string? idCard = null,
            CancellationToken cancellationToken = default);

        Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default);

        Task<CardOperationResultDto> AssignCardAsync(
            SaveCreditCardDto dto,
            CancellationToken cancellationToken = default);

        Task<CardDetailDto> GetDetailAsync(
            int cardId,
            int page,
            int pageSize = 20,
            CancellationToken cancellationToken = default);

        Task<CardDetailDto> GetFullDetailAsync(
            int cardId,
            CancellationToken cancellationToken = default);

        Task<CreditCardDto> GetForEditAsync(
            int cardId,
            CancellationToken cancellationToken = default);

        Task<CardOperationResultDto> UpdateCreditLimitAsync(
            int cardId,
            UpdateCreditLimitDto dto,
            CancellationToken cancellationToken = default);

        Task<CreditCardDto> GetForCancellationAsync(
            int cardId,
            CancellationToken cancellationToken = default);

        Task CancelCardAsync(
            int cardId,
            CancellationToken cancellationToken = default);
    }
}
