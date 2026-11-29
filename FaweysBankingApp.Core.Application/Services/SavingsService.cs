using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class SavingsService : ISavingsService
    {
        private const int MinPage = 1;

        private readonly ISavingsAccountRepository _savingsAccounts;
        private readonly IGenericRepository<Loan> _loans;
        private readonly IGenericRepository<LoanInstallment> _loanInstallments;
        private readonly IGenericRepository<CreditCard> _creditCards;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IUserQueryService _userQueryService;
        private readonly ICurrentUserService _currentUserService;
        private readonly IProductNumberGenerator _numberGenerator;
        private readonly IMapper _mapper;
        private readonly ILogger<SavingsService> _logger;

        public SavingsService(
            ISavingsAccountRepository savingsAccounts,
            IGenericRepository<Loan> loans,
            IGenericRepository<LoanInstallment> loanInstallments,
            IGenericRepository<CreditCard> creditCards,
            IUnitOfWork unitOfWork,
            IUserQueryService userQueryService,
            ICurrentUserService currentUserService,
            IProductNumberGenerator numberGenerator,
            IMapper mapper,
            ILogger<SavingsService> logger)
        {
            _savingsAccounts = savingsAccounts ?? throw new ArgumentNullException(nameof(savingsAccounts));
            _loans = loans ?? throw new ArgumentNullException(nameof(loans));
            _loanInstallments = loanInstallments ?? throw new ArgumentNullException(nameof(loanInstallments));
            _creditCards = creditCards ?? throw new ArgumentNullException(nameof(creditCards));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _userQueryService = userQueryService ?? throw new ArgumentNullException(nameof(userQueryService));
            _currentUserService = currentUserService ?? throw new ArgumentNullException(nameof(currentUserService));
            _numberGenerator = numberGenerator ?? throw new ArgumentNullException(nameof(numberGenerator));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<PagedResult<SavingsAccountDto>> GetPagedAsync(
            SavingsAccountFilterDto filter,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(filter);

            int page = filter.Page < MinPage ? MinPage : filter.Page;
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
                    throw new BusinessException("No existe un cliente registrado con esta cédula.");
                }

                clientId = client.ClientId;
            }

            AccountStatus? status;
            bool activeFirst = false;

            switch (filter.StatusFilter)
            {
                case SavingsAccountStatusFilter.Active:
                    status = AccountStatus.Active;
                    break;

                case SavingsAccountStatusFilter.Cancelled:
                    status = AccountStatus.Cancelled;
                    break;

                case SavingsAccountStatusFilter.All:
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
                        status = AccountStatus.Active;
                    }
                    break;
            }

            if (clientId is not null)
            {
                bool hasAccounts = await _savingsAccounts.ClientHasAccountsAsync(clientId, cancellationToken);
                if (!hasAccounts)
                {
                    throw new BusinessException("Este cliente no tiene cuentas de ahorro registradas.");
                }
            }

            PagedResult<SavingsAccount> pageResult = await _savingsAccounts.GetPagedAsync(
                page,
                pageSize,
                clientId,
                status,
                filter.AccountType,
                activeFirst,
                cancellationToken);

            IReadOnlyDictionary<string, string> names = await GetClientNamesAsync(
                pageResult.Data,
                cancellationToken);

            IReadOnlyList<SavingsAccountDto> dtos = pageResult.Data
                .Select(entity =>
                {
                    SavingsAccountDto dto = _mapper.Map<SavingsAccountDto>(entity);

                    if (names.TryGetValue(entity.ClientId, out string? fullName))
                    {
                        dto.ClientFullName = fullName;
                    }
                    else
                    {
                        dto.ClientFullName = string.Empty;
                        _logger.LogWarning(
                            "No se encontró el nombre del cliente {ClientId} al listar cuentas de ahorro.",
                            entity.ClientId);
                    }

                    return dto;
                })
                .ToList();

            return new PagedResult<SavingsAccountDto>
            {
                Page = pageResult.Page,
                PageSize = pageResult.PageSize,
                TotalRecords = pageResult.TotalRecords,
                Data = dtos
            };
        }

        public async Task<IReadOnlyList<ClientSelectionDto>> GetSelectableClientsAsync(
            string? idCardFilter = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<ClientSummaryDto> clients = await _userQueryService.GetActiveClientsAsync(
                idCardFilter,
                cancellationToken);

            if (clients.Count == 0)
            {
                return [];
            }

            IReadOnlyDictionary<string, decimal> debts = await GetTotalDebtByClientAsync(
                clients.Select(client => client.ClientId).ToList(),
                cancellationToken);

            return clients
                .Select(client => new ClientSelectionDto
                {
                    ClientId = client.ClientId,
                    IdCard = client.IdCard,
                    FullName = client.FullName,
                    Email = client.Email,
                    TotalDebt = debts.TryGetValue(client.ClientId, out decimal debt) ? debt : 0m
                })
                .ToList();
        }

        public async Task ValidateSelectedClientAsync(
            string? clientId,
            CancellationToken cancellationToken = default)
        {
            _ = await GetValidatedClientOrThrowAsync(clientId, cancellationToken);
        }

        public async Task<SavingsAccountDto> CreateSecondaryAccountAsync(
            SaveSavingsAccountDto dto,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            ClientSummaryDto client = await GetValidatedClientOrThrowAsync(dto.ClientId, cancellationToken);

            if (dto.InitialBalance < 0m)
            {
                throw new BusinessException("El balance inicial no puede ser negativo.");
            }

            string? adminId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(adminId))
            {
                throw new InvalidOperationException("No se pudo identificar al administrador autenticado.");
            }

            SavingsAccount? createdAccount = null;

            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                string accountNumber = await _numberGenerator.GenerateSavingsAccountNumberAsync(cancellationToken);

                SavingsAccount account = _mapper.Map<SavingsAccount>(dto);
                account.AccountNumber = accountNumber;
                account.ClientId = client.ClientId;
                account.Type = AccountType.Secondary;
                account.Status = AccountStatus.Active;
                account.CreatedByUserId = adminId;
                account.CreatedAt = DateTime.UtcNow;

                if (dto.InitialBalance > 0m)
                {
                    account.Transactions.Add(new Transaction
                    {
                        Amount = dto.InitialBalance,
                        Type = TransactionType.Credit,
                        Status = TransactionStatus.Approved,
                        Operation = OperationType.InitialBalance,
                        Origin = "APERTURA",
                        Beneficiary = accountNumber,
                        ResponsibleUserId = adminId
                    });
                }

                await _savingsAccounts.AddAsync(account, cancellationToken);
                await _unitOfWork.SaveChangesAsync();

                createdAccount = account;
            });

            if (createdAccount is null)
            {
                throw new InvalidOperationException("La cuenta secundaria no pudo ser creada.");
            }

            SavingsAccountDto result = _mapper.Map<SavingsAccountDto>(createdAccount);
            result.ClientFullName = client.FullName;

            _logger.LogInformation(
                "Cuenta secundaria creada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                "Cuenta=****{Last4}, BalanceInicial={Balance}, Resultado=OK.",
                adminId,
                _currentUserService.Role,
                _currentUserService.CorrelationId,
                createdAccount.AccountNumber[^4..],
                dto.InitialBalance);

            return result;
        }

        private async Task<ClientSummaryDto> GetValidatedClientOrThrowAsync(
            string? clientId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new BusinessException("Debe seleccionar un cliente para continuar.");
            }

            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId.Trim(),
                cancellationToken);

            if (client is null)
            {
                throw new BusinessException("El cliente seleccionado no existe.");
            }

            if (!client.IsActive)
            {
                throw new BusinessException("Solo se puede asignar cuentas de ahorro a clientes activos.");
            }

            SavingsAccount? primaryAccount = await _savingsAccounts.GetActivePrimaryByClientAsync(
                client.ClientId,
                cancellationToken);

            if (primaryAccount is null)
            {
                throw new BusinessException(
                    "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.");
            }

            return client;
        }
        private async Task<IReadOnlyDictionary<string, string>> GetClientNamesAsync(
            IReadOnlyList<SavingsAccount> accounts,
            CancellationToken cancellationToken)
        {
            List<string> clientIds = accounts
                .Select(account => account.ClientId)
                .Distinct()
                .ToList();

            if (clientIds.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            return await _userQueryService.GetNamesByIdsAsync(clientIds, cancellationToken);
        }
        private async Task<IReadOnlyDictionary<string, decimal>> GetTotalDebtByClientAsync(
            IReadOnlyCollection<string> clientIds,
            CancellationToken cancellationToken)
        {
            Dictionary<string, decimal> debts = clientIds
                .Distinct()
                .ToDictionary(id => id, _ => 0m);

            if (debts.Count == 0)
            {
                return debts;
            }

            List<string> ids = debts.Keys.ToList();

            IReadOnlyList<Loan> loans = await _loans.FindAsync(
                loan => ids.Contains(loan.ClientId) && loan.Status == LoanStatus.Active,
                cancellationToken);

            if (loans.Count > 0)
            {
                List<int> loanIds = loans.Select(loan => loan.Id).ToList();

                IReadOnlyList<LoanInstallment> installments = await _loanInstallments.FindAsync(
                    installment => loanIds.Contains(installment.LoanId) &&
                                   installment.PaymentStatus != InstallmentPaymentStatus.Paid,
                    cancellationToken);

                foreach (Loan loan in loans)
                {
                    decimal pending = installments
                        .Where(installment => installment.LoanId == loan.Id)
                        .Sum(installment => installment.PendingAmount);

                    if (debts.ContainsKey(loan.ClientId))
                    {
                        debts[loan.ClientId] += pending;
                    }
                }
            }

            IReadOnlyList<CreditCard> cards = await _creditCards.FindAsync(
                card => ids.Contains(card.ClientId) && card.Status == CardStatus.Active,
                cancellationToken);

            foreach (CreditCard card in cards)
            {
                if (debts.ContainsKey(card.ClientId))
                {
                    debts[card.ClientId] += card.CurrentDebt;
                }
            }

            return debts;
        }
    }
}