using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Emails;
using FaweysBankingApp.Core.Application.Common.Loans;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class LoanService : ILoanService
    {
        private static readonly HashSet<int> AllowedTerms =
        [
            6, 12, 18, 24, 30, 36, 42, 48, 54, 60
        ];

        private readonly ILoanRepository _loans;
        private readonly IGenericRepository<LoanInstallment> _installments;
        private readonly ISavingsAccountRepository _accounts;
        private readonly IGenericRepository<Transaction> _transactions;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserQueryService _userQueryService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IProductNumberGenerator _numberGenerator;
        private readonly IEmailService _emailService;
        private readonly IDateTimeProvider _dateTimeProvider;
        private readonly IClientDebtService _clientDebtService;
        private readonly IMapper _mapper;
        private readonly ILogger<LoanService> _logger;

        public LoanService(
            ILoanRepository loans,
            IGenericRepository<LoanInstallment> installments,
            ISavingsAccountRepository accounts,
            IGenericRepository<Transaction> transactions,
            IUnitOfWork unitOfWork,
            IUserQueryService userQueryService,
            ICurrentUserService currentUserService,
            IProductNumberGenerator numberGenerator,
            IEmailService emailService,
            IDateTimeProvider dateTimeProvider,
            IClientDebtService clientDebtService,
            IMapper mapper,
            ILogger<LoanService> logger)
        {
            _loans = loans ?? throw new ArgumentNullException(nameof(loans));
            _installments = installments ?? throw new ArgumentNullException(nameof(installments));
            _accounts = accounts ?? throw new ArgumentNullException(nameof(accounts));
            _transactions = transactions ?? throw new ArgumentNullException(nameof(transactions));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _userQueryService = userQueryService ?? throw new ArgumentNullException(nameof(userQueryService));
            _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
            _numberGenerator = numberGenerator ?? throw new ArgumentNullException(nameof(numberGenerator));
            _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
            _dateTimeProvider = dateTimeProvider ?? throw new ArgumentNullException(nameof(dateTimeProvider));
            _clientDebtService = clientDebtService ?? throw new ArgumentNullException(nameof(clientDebtService));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<PagedResult<LoanDto>> GetPagedAsync(
            LoanFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(filter);

            int page = filter.Page < PaginationDefaults.DefaultPage
                ? PaginationDefaults.DefaultPage
                : filter.Page;

            int pageSize = filter.PageSize is < 1 or > PaginationDefaults.MaxPageSize
                ? PaginationDefaults.MaxPageSize
                : filter.PageSize;

            bool searchingByClient = !string.IsNullOrWhiteSpace(filter.IdCard);
            string? clientId = null;

            if (searchingByClient)
            {
                ClientSummaryDto? client = await _userQueryService.GetClientByIdCardAsync(
                    filter.IdCard!.Trim(),
                    cancellationToken);

                if (client is null)
                {
                    throw new BusinessException(LoanMessages.ClientNotFoundByIdCard);
                }

                clientId = client.ClientId;
            }

            LoanStatus? status;
            bool activeFirst = false;

            switch (filter.StatusFilter)
            {
                case LoanStatusFilter.Active:
                    status = LoanStatus.Active;
                    break;

                case LoanStatusFilter.Completed:
                    status = LoanStatus.Completed;
                    break;

                case LoanStatusFilter.All:
                    status = null;
                    activeFirst = searchingByClient;
                    break;

                default:
                    if (searchingByClient)
                    {
                        status = null;
                        activeFirst = true;
                    }
                    else
                    {
                        status = LoanStatus.Active;
                    }

                    break;
            }

            if (clientId is not null)
            {
                bool hasLoans = await _loans.ExistsAsync(
                    loan => loan.ClientId == clientId,
                    cancellationToken);

                if (!hasLoans)
                {
                    throw new BusinessException(LoanMessages.ClientWithoutLoans);
                }
            }

            PagedResult<Loan> pageResult = await _loans.GetPagedAsync(
                page,
                pageSize,
                clientId,
                status,
                activeFirst,
                cancellationToken);

            IReadOnlyDictionary<string, string> names =
                await _userQueryService.GetNamesByIdsAsync(
                    pageResult.Data.Select(loan => loan.ClientId),
                    cancellationToken);

            IReadOnlyList<LoanInstallment> installments =
                await _loans.GetInstallmentsByLoanIdsAsync(
                    pageResult.Data.Select(loan => loan.Id),
                    cancellationToken);

            ILookup<int, LoanInstallment> installmentsByLoan =
                installments.ToLookup(installment => installment.LoanId);

            DateTime now = _dateTimeProvider.UtcNow;

            IReadOnlyList<LoanDto> dtos = pageResult.Data
                .Select(loan =>
                {
                    string fullName = names.TryGetValue(loan.ClientId, out string? name)
                        ? name
                        : string.Empty;

                    if (string.IsNullOrWhiteSpace(fullName))
                    {
                        _logger.LogWarning(
                            "No se encontró el nombre del cliente {ClientId} al listar préstamos.",
                            loan.ClientId);
                    }

                    return MapLoan(loan, fullName, installmentsByLoan[loan.Id], now);
                })
                .ToList();

            return new PagedResult<LoanDto>
            {
                Page = pageResult.Page,
                PageSize = pageResult.PageSize,
                TotalRecords = pageResult.TotalRecords,
                Data = dtos
            };
        }

        public async Task<LoanClientSelectionDto> GetClientSelectionAsync(
            string? idCard = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ClientSummaryDto> clients =
                await _userQueryService.GetActiveClientsAsync(idCard?.Trim(), cancellationToken);

            IReadOnlyList<string> clientsWithActiveLoan =
                await _loans.GetClientIdsWithActiveLoanAsync(cancellationToken);

            HashSet<string> unavailable = clientsWithActiveLoan
                .ToHashSet(StringComparer.Ordinal);

            IReadOnlyList<ClientSummaryDto> eligible = clients
                .Where(client => !unavailable.Contains(client.ClientId))
                .ToList();

            decimal averageDebt =
                await _clientDebtService.GetAverageDebtOfActiveClientsAsync(cancellationToken);

            IReadOnlyDictionary<string, decimal> debts =
                await _clientDebtService.GetTotalDebtByClientIdsAsync(
                    eligible.Select(client => client.ClientId),
                    cancellationToken);

            return new LoanClientSelectionDto
            {
                AverageDebt = averageDebt,
                Clients = eligible
                    .Select(client => new ClientSelectionDto
                    {
                        ClientId = client.ClientId,
                        IdCard = client.IdCard,
                        FullName = client.FullName,
                        Email = client.Email,
                        TotalDebt = debts.TryGetValue(client.ClientId, out decimal debt)
                            ? debt
                            : 0m
                    })
                    .ToList()
            };
        }

        public async Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default)
        {
            ClientSummaryDto client = await GetActiveClientOrThrowAsync(
                clientId,
                cancellationToken);

            if (await _loans.ClientHasActiveLoanAsync(client.ClientId, cancellationToken))
            {
                throw new BusinessException(LoanMessages.ClientHasActiveLoan);
            }
        }

        public async Task<LoanRiskAssessmentDto> EvaluateRiskAsync(
            SaveLoanDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            ClientSummaryDto client = await GetActiveClientOrThrowAsync(
                dto.ClientId,
                cancellationToken);

            if (await _loans.ClientHasActiveLoanAsync(client.ClientId, cancellationToken))
            {
                throw new BusinessException(LoanMessages.ClientHasActiveLoan);
            }

            int term = NormalizeTerm(dto.TermInMonths);
            decimal amount = NormalizeAmount(dto.Amount);
            decimal rate = NormalizeRate(dto.AnnualInterestRate);

            DateTime now = _dateTimeProvider.UtcNow;

            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(amount, rate, term, now);

            decimal currentDebt =
                await _clientDebtService.GetTotalDebtByClientIdAsync(
                    client.ClientId,
                    cancellationToken);

            decimal averageDebt =
                await _clientDebtService.GetAverageDebtOfActiveClientsAsync(cancellationToken);

            decimal totalToPay = schedule.Sum(item => item.InstallmentAmount);
            decimal projectedDebt = FrenchAmortization.Round(currentDebt + totalToPay);

            string? warning = BuildRiskWarning(currentDebt, projectedDebt, averageDebt);

            return new LoanRiskAssessmentDto
            {
                CurrentDebt = FrenchAmortization.Round(currentDebt),
                AverageDebt = FrenchAmortization.Round(averageDebt),
                ProjectedDebt = projectedDebt,
                MonthlyPayment = schedule.Count > 0 ? schedule[0].InstallmentAmount : 0m,
                TotalToPay = FrenchAmortization.Round(totalToPay),
                RequiresConfirmation = warning is not null,
                WarningMessage = warning
            };
        }

        public async Task<LoanOperationResultDto> CreateAsync(
            SaveLoanDto dto,
            bool riskConfirmed = false,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            ClientSummaryDto client = await GetActiveClientOrThrowAsync(
                dto.ClientId,
                cancellationToken);

            if (await _loans.ClientHasActiveLoanAsync(client.ClientId, cancellationToken))
            {
                throw new BusinessException(LoanMessages.ClientHasActiveLoan);
            }

            int term = NormalizeTerm(dto.TermInMonths);
            decimal amount = NormalizeAmount(dto.Amount);
            decimal rate = NormalizeRate(dto.AnnualInterestRate);

            DateTime now = _dateTimeProvider.UtcNow;

            IReadOnlyList<LoanScheduleItem> schedule =
                FrenchAmortization.BuildSchedule(amount, rate, term, now);

            if (!riskConfirmed)
            {
                decimal currentDebt =
                    await _clientDebtService.GetTotalDebtByClientIdAsync(
                        client.ClientId,
                        cancellationToken);

                decimal averageDebt =
                    await _clientDebtService.GetAverageDebtOfActiveClientsAsync(cancellationToken);

                decimal projectedDebt = FrenchAmortization.Round(
                    currentDebt + schedule.Sum(item => item.InstallmentAmount));

                string? warning = BuildRiskWarning(currentDebt, projectedDebt, averageDebt);

                if (warning is not null)
                {
                    return new LoanOperationResultDto
                    {
                        RequiresConfirmation = true,
                        WarningMessage = warning
                    };
                }
            }

            SavingsAccount account = await _accounts.GetTrackedActivePrimaryByClientAsync(
                client.ClientId,
                cancellationToken)
                ?? throw new BusinessException(LoanMessages.NoPrimaryAccount);

            string adminId = GetRequiredAdminId();

            Loan? createdLoan = null;
            List<LoanInstallment>? createdInstallments = null;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                string loanNumber = await _numberGenerator.GenerateLoanNumberAsync(
                    cancellationToken);

                Loan loan = _mapper.Map<Loan>(dto);
                loan.LoanNumber = loanNumber;
                loan.ClientId = client.ClientId;
                loan.CapitalAmount = amount;
                loan.TermInMonths = term;
                loan.AnnualInterestRate = rate;
                loan.Status = LoanStatus.Active;
                loan.CreatedByUserId = adminId;
                loan.CreatedAt = now;

                await _loans.AddAsync(loan, cancellationToken);
                await _unitOfWork.SaveChangesAsync();

                List<LoanInstallment> installments = schedule
                    .Select(item => new LoanInstallment
                    {
                        LoanId = loan.Id,
                        InstallmentNumber = item.InstallmentNumber,
                        DueDate = item.DueDate,
                        InstallmentAmount = item.InstallmentAmount,
                        InterestAmount = item.InterestAmount,
                        CapitalAmount = item.CapitalAmount,
                        PendingAmount = item.PendingAmount,
                        PaymentStatus = InstallmentPaymentStatus.Pending,
                        IsLate = false
                    })
                    .ToList();

                await _installments.AddRangeAsync(installments, cancellationToken);

                account.Balance = FrenchAmortization.Round(account.Balance + amount);
                await _accounts.UpdateAsync(account, cancellationToken);

                await _transactions.AddAsync(new Transaction
                {
                    Amount = amount,
                    Type = TransactionType.Credit,
                    Status = TransactionStatus.Approved,
                    Operation = OperationType.LoanDisbursement,
                    Origin = loan.LoanNumber,
                    Beneficiary = account.AccountNumber,
                    ResponsibleUserId = adminId,
                    SavingsAccountId = account.Id
                }, cancellationToken);

                await _unitOfWork.SaveChangesAsync();

                createdLoan = loan;
                createdInstallments = installments;
            });

            if (createdLoan is null)
            {
                throw new InvalidOperationException("El préstamo no pudo ser creado.");
            }

            LoanDto loanDto = MapLoan(
                createdLoan,
                client.FullName,
                createdInstallments ?? [],
                now);

            decimal monthlyPayment = schedule[0].InstallmentAmount;

            bool notificationSent = await TrySendEmailAsync(
                client.Email,
                LoanEmailBuilder.BuildApproved(loanDto, client.FullName, monthlyPayment),
                loanDto.LoanNumber,
                cancellationToken);

            _logger.LogInformation(
                "Préstamo asignado. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Préstamo={LoanNumber}, Cliente={ClientId}, Monto={Amount}, Plazo={Term}, " +
                "Tasa={Rate}, CorreoEnviado={Sent}, Resultado=OK.",
                adminId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                loanDto.LoanNumber,
                client.ClientId,
                amount,
                term,
                rate,
                notificationSent);

            return new LoanOperationResultDto
            {
                Loan = loanDto,
                NotificationSent = notificationSent
            };
        }

        public async Task<LoanDetailDto> GetDetailAsync(
            int loanId,
            CancellationToken cancellationToken = default)
        {
            Loan loan = await GetLoanWithInstallmentsOrThrowAsync(loanId, cancellationToken);

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                loan.ClientId,
                cancellationToken);

            DateTime now = _dateTimeProvider.UtcNow;

            return new LoanDetailDto
            {
                Loan = MapLoan(loan, client?.FullName ?? string.Empty, loan.Installments, now),
                Installments = loan.Installments
                    .OrderBy(installment => installment.InstallmentNumber)
                    .Select(MapInstallment)
                    .ToList()
            };
        }

        public async Task<LoanDto> GetForEditAsync(
            int loanId,
            CancellationToken cancellationToken = default)
        {
            Loan loan = await GetLoanWithInstallmentsOrThrowAsync(loanId, cancellationToken);

            if (loan.Status != LoanStatus.Active)
            {
                throw new BusinessException(LoanMessages.LoanNotActive);
            }

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                loan.ClientId,
                cancellationToken);

            return MapLoan(
                loan,
                client?.FullName ?? string.Empty,
                loan.Installments,
                _dateTimeProvider.UtcNow);
        }

        public async Task<LoanOperationResultDto> UpdateRateAsync(
            int loanId,
            UpdateLoanRateDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            Loan loan = await GetLoanWithInstallmentsOrThrowAsync(loanId, cancellationToken);

            if (loan.Status != LoanStatus.Active)
            {
                throw new BusinessException(LoanMessages.LoanNotActive);
            }

            decimal newRate = NormalizeRate(dto.AnnualInterestRate);
            DateTime now = _dateTimeProvider.UtcNow;

            List<LoanInstallment> future = loan.Installments
                .Where(installment =>
                    installment.PaymentStatus == InstallmentPaymentStatus.Pending &&
                    installment.DueDate.Date > now.Date)
                .OrderBy(installment => installment.InstallmentNumber)
                .ToList();

            if (future.Count == 0)
            {
                throw new BusinessException(LoanMessages.NoFutureInstallments);
            }

            List<LoanScheduleItem> currentSchedule = future
                .Select(installment => new LoanScheduleItem(
                    installment.InstallmentNumber,
                    installment.DueDate,
                    installment.InstallmentAmount,
                    installment.InterestAmount,
                    installment.CapitalAmount,
                    installment.PendingAmount))
                .ToList();

            IReadOnlyList<LoanScheduleItem> recalculated =
                FrenchAmortization.RecalculateFuture(currentSchedule, newRate);

            ILookup<int, LoanScheduleItem> byNumber =
                recalculated.ToLookup(item => item.InstallmentNumber);

            foreach (LoanInstallment installment in future)
            {
                LoanScheduleItem updated = byNumber[installment.InstallmentNumber].Single();

                installment.InstallmentAmount = updated.InstallmentAmount;
                installment.InterestAmount = updated.InterestAmount;
                installment.CapitalAmount = updated.CapitalAmount;
                installment.PendingAmount = updated.PendingAmount;
            }

            loan.AnnualInterestRate = newRate;

            await _loans.UpdateAsync(loan, cancellationToken);
            await _unitOfWork.SaveChangesAsync();

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                loan.ClientId,
                cancellationToken);

            LoanDto loanDto = MapLoan(
                loan,
                client?.FullName ?? string.Empty,
                loan.Installments,
                now);

            LoanScheduleItem next = recalculated
                .OrderBy(item => item.InstallmentNumber)
                .First();

            bool notificationSent = false;

            if (client is null)
            {
                _logger.LogWarning(
                    "No se encontró el cliente {ClientId} al notificar el cambio de tasa. Préstamo={LoanNumber}.",
                    loan.ClientId,
                    loanDto.LoanNumber);
            }
            else
            {
                notificationSent = await TrySendEmailAsync(
                    client.Email,
                    LoanEmailBuilder.BuildRateUpdated(
                        loanDto,
                        client.FullName,
                        next.InstallmentAmount,
                        next.DueDate),
                    loanDto.LoanNumber,
                    cancellationToken);
            }

            _logger.LogInformation(
                "Tasa de préstamo actualizada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Préstamo={LoanNumber}, NuevaTasa={Rate}, CuotasRecalculadas={Count}, " +
                "CorreoEnviado={Sent}, Resultado=OK.",
                _currentUserService.UserId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                loanDto.LoanNumber,
                newRate,
                recalculated.Count,
                notificationSent);

            return new LoanOperationResultDto
            {
                Loan = loanDto,
                NotificationSent = notificationSent
            };
        }

        private async Task<ClientSummaryDto> GetActiveClientOrThrowAsync(
            string? clientId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new BusinessException(LoanMessages.ClientRequired);
            }

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId.Trim(),
                cancellationToken);

            if (client is null)
            {
                throw new BusinessException(LoanMessages.ClientNotFound);
            }

            if (!client.IsActive)
            {
                throw new BusinessException(LoanMessages.ClientInactive);
            }

            return client;
        }

        private async Task<Loan> GetLoanWithInstallmentsOrThrowAsync(
            int loanId,
            CancellationToken cancellationToken)
        {
            Loan? loan = await _loans.GetWithInstallmentsAsync(loanId, cancellationToken);

            return loan ?? throw new BusinessException(LoanMessages.LoanNotFound);
        }

        private LoanDto MapLoan(
            Loan loan,
            string clientFullName,
            IEnumerable<LoanInstallment> installments,
            DateTime now)
        {
            List<LoanInstallment> list = installments.ToList();

            LoanDto dto = _mapper.Map<LoanDto>(loan);
            dto.ClientFullName = clientFullName;
            dto.TotalInstallments = loan.TermInMonths > 0
                ? loan.TermInMonths
                : list.Count;
            dto.PaidInstallments = list.Count(
                installment => installment.PaymentStatus == InstallmentPaymentStatus.Paid);
            dto.PendingAmount = FrenchAmortization.Round(
                list.Sum(installment => installment.PendingAmount));

            List<LoanInstallment> ordered = list
                .OrderBy(installment => installment.InstallmentNumber)
                .ToList();

            dto.MonthlyInstallment = ordered.Count > 0
                ? ordered[0].InstallmentAmount
                : 0m;

            dto.TotalAmountToPay = FrenchAmortization.Round(
                list.Sum(installment => installment.InstallmentAmount));

            dto.ClientIsLate = list.Any(installment =>
                installment.PaymentStatus != InstallmentPaymentStatus.Paid &&
                installment.DueDate.Date < now.Date);

            return dto;
        }

        private LoanInstallmentDto MapInstallment(LoanInstallment installment)
            => new()
            {
                Id = installment.Id,
                InstallmentNumber = installment.InstallmentNumber,
                DueDate = installment.DueDate,
                InstallmentAmount = installment.InstallmentAmount,
                InterestAmount = installment.InterestAmount,
                CapitalAmount = installment.CapitalAmount,
                PendingAmount = installment.PendingAmount,
                PaymentStatus = installment.PaymentStatus,
                IsLate = installment.PaymentStatus != InstallmentPaymentStatus.Paid &&
                         installment.DueDate.Date < _dateTimeProvider.UtcNow.Date
            };

        private static string? BuildRiskWarning(
            decimal currentDebt,
            decimal projectedDebt,
            decimal averageDebt)
        {
            if (currentDebt > averageDebt)
            {
                return LoanMessages.HighRiskCurrent;
            }

            if (projectedDebt > averageDebt)
            {
                return LoanMessages.HighRiskProjected;
            }

            return null;
        }

        private async Task<bool> TrySendEmailAsync(
            string? recipient,
            LoanEmailContent content,
            string loanNumber,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(recipient))
            {
                _logger.LogWarning(
                    "No se envió el correo de préstamo: el cliente no tiene correo. Préstamo={LoanNumber}.",
                    loanNumber);

                return false;
            }

            try
            {
                return await _emailService.SendAsync(
                    recipient,
                    content.Subject,
                    content.Body,
                    cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "No se pudo enviar el correo de préstamo. Tipo={ExceptionType}, Préstamo={LoanNumber}.",
                    exception.GetType().Name,
                    loanNumber);

                return false;
            }
        }

        private string GetRequiredAdminId()
        {
            string? adminId = _currentUserService.UserId;

            if (string.IsNullOrWhiteSpace(adminId))
            {
                throw new InvalidOperationException(
                    "No se pudo identificar al administrador autenticado.");
            }

            return adminId;
        }

        private static int NormalizeTerm(int? termInMonths)
        {
            if (!termInMonths.HasValue)
            {
                throw new BusinessException(LoanMessages.TermRequired);
            }

            if (!AllowedTerms.Contains(termInMonths.Value))
            {
                throw new BusinessException(LoanMessages.TermInvalid);
            }

            return termInMonths.Value;
        }

        private static decimal NormalizeAmount(decimal? amount)
        {
            if (!amount.HasValue)
            {
                throw new BusinessException(LoanMessages.AmountRequired);
            }

            decimal normalized = FrenchAmortization.Round(amount.Value);

            if (normalized <= 0m)
            {
                throw new BusinessException(LoanMessages.AmountMustBePositive);
            }

            return normalized;
        }

        private static decimal NormalizeRate(decimal? annualInterestRate)
        {
            if (!annualInterestRate.HasValue)
            {
                throw new BusinessException(LoanMessages.RateRequired);
            }

            decimal normalized = decimal.Round(
                annualInterestRate.Value,
                4,
                MidpointRounding.AwayFromZero);

            if (normalized < 0m)
            {
                throw new BusinessException(LoanMessages.RateCannotBeNegative);
            }

            return normalized;
        }
    }
}
