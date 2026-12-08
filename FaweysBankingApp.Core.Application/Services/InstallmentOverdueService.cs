using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class InstallmentOverdueService : IInstallmentOverdueService
    {
        private readonly ILoanRepository _loans;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly ILogger<InstallmentOverdueService> _logger;

        public InstallmentOverdueService(
            ILoanRepository loans,
            IUnitOfWork unitOfWork,
            IDateTimeProvider dateTimeProvider,
            ILogger<InstallmentOverdueService> logger)
        {
            _loans = loans ?? throw new ArgumentNullException(nameof(loans));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _dateTimeProvider = dateTimeProvider ?? throw new ArgumentNullException(nameof(dateTimeProvider));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<int> MarkOverdueInstallmentsAsync(
            CancellationToken cancellationToken = default)
        {
            DateTime today = _dateTimeProvider.UtcNow.Date;

            IReadOnlyList<LoanInstallment> installments =
                await _loans.GetInstallmentsForOverdueEvaluationAsync(today, cancellationToken);

            int updated = 0;

            foreach (LoanInstallment installment in installments)
            {
                bool shouldBeLate =
                    installment.PaymentStatus != InstallmentPaymentStatus.Paid &&
                    installment.DueDate.Date < today &&
                    installment.Loan is not null &&
                    installment.Loan.Status == LoanStatus.Active;

                if (installment.IsLate == shouldBeLate)
                {
                    continue;
                }

                installment.IsLate = shouldBeLate;
                updated++;
            }

            if (updated > 0)
            {
                await _unitOfWork.SaveChangesAsync();
            }

            _logger.LogInformation(
                "Control automático de cuotas atrasadas ejecutado. Fecha={Date}, CuotasActualizadas={Updated}.",
                today,
                updated);

            return updated;
        }
    }
}
