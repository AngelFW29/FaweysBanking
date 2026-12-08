using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Loan;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ILoanService
    {
        Task<PagedResult<LoanDto>> GetPagedAsync(
            LoanFilterDto filter,
            CancellationToken cancellationToken = default);

        Task<LoanClientSelectionDto> GetClientSelectionAsync(
            string? idCard = null,
            CancellationToken cancellationToken = default);

        Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default);

        Task<LoanRiskAssessmentDto> EvaluateRiskAsync(
            SaveLoanDto dto,
            CancellationToken cancellationToken = default);

        Task<LoanOperationResultDto> CreateAsync(
            SaveLoanDto dto,
            bool riskConfirmed = false,
            CancellationToken cancellationToken = default);

        Task<LoanDetailDto> GetDetailAsync(
            int loanId,
            CancellationToken cancellationToken = default);

        Task<LoanDto> GetForEditAsync(
            int loanId,
            CancellationToken cancellationToken = default);

        Task<LoanOperationResultDto> UpdateRateAsync(
            int loanId,
            UpdateLoanRateDto dto,
            CancellationToken cancellationToken = default);
    }
}
