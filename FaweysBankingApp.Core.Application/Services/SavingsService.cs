using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Messages;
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
        private readonly ITransactionRepository _transactions;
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
            ITransactionRepository transactions,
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
            _transactions = transactions ?? throw new ArgumentNullException(nameof(transactions));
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

        /// <summary>
        /// Obtiene la cabecera de la cuenta y su página de transacciones, de la más
        /// reciente a la más antigua, con un máximo de 20 por página.
        /// </summary>
        /// <remarks>
        /// Supuesto: el documento no define un mensaje para "cuenta inexistente" en el
        /// detalle; se reutiliza el de la cancelación: "La cuenta seleccionada no existe.".
        /// La WebApp no menciona paginación para esta pantalla, pero la API sí y el
        /// requisito técnico general exige listados paginados con máximo 20.
        /// </remarks>
        public async Task<SavingsAccountDetailDto> GetDetailAsync(
            string accountNumber,
            int page,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            SavingsAccount account = await GetAccountByNumberOrThrowAsync(
                accountNumber,
                cancellationToken);

            int normalizedPage = NormalizePage(page);
            int normalizedPageSize = NormalizePageSize(pageSize);

            IReadOnlyDictionary<string, string> names = await _userQueryService.GetNamesByIdsAsync(
                [account.ClientId],
                cancellationToken);

            PagedResult<Transaction> transactions = await _transactions.GetPagedByAccountIdAsync(
                account.Id,
                normalizedPage,
                normalizedPageSize,
                cancellationToken);

            return new SavingsAccountDetailDto
            {
                AccountNumber = account.AccountNumber,
                ClientFullName = names.TryGetValue(account.ClientId, out string? fullName)
                    ? fullName
                    : string.Empty,
                Balance = account.Balance,
                Type = account.Type,
                Status = account.Status,
                Transactions = new PagedResult<AccountTransactionDto>
                {
                    Page = transactions.Page,
                    PageSize = transactions.PageSize,
                    TotalRecords = transactions.TotalRecords,
                    Data = transactions.Data
                        .Select(transaction => _mapper.Map<AccountTransactionDto>(transaction))
                        .ToList()
                }
            };
        }

        /// <summary>
        /// Valida que una cuenta pueda cancelarse y devuelve su DTO para la pantalla
        /// de confirmación. Orden del documento: existe → activa → secundaria →
        /// el cliente tiene una cuenta principal activa.
        /// </summary>
        public async Task<SavingsAccountDto> ValidateCancellationAsync(
            string accountNumber,
            CancellationToken cancellationToken = default)
        {
            SavingsAccount account = EnsureCancellable(
                await GetAccountByNumberOrThrowAsync(accountNumber, cancellationToken));

            _ = await GetActivePrimaryOrThrowAsync(account.ClientId, cancellationToken);

            SavingsAccountDto dto = _mapper.Map<SavingsAccountDto>(account);
            dto.ClientFullName = await GetClientFullNameAsync(account.ClientId, cancellationToken);

            return dto;
        }

        /// <summary>
        /// Cancela una cuenta secundaria activa. Si tiene balance, lo transfiere a la
        /// cuenta principal del mismo cliente dentro de la misma transacción de base
        /// de datos: un DÉBITO en la secundaria y un CRÉDITO en la principal.
        /// </summary>
        /// <remarks>
        /// Concurrencia: el modelo actual no tiene token de concurrencia (RowVersion o
        /// equivalente) en <see cref="SavingsAccount"/>. Entre leer el balance y guardar,
        /// otra operación podría modificarlo; el riesgo residual queda documentado para
        /// corregirse con un token de concurrencia en una tarea posterior. No se elimina
        /// la cuenta ni sus transacciones: solo se cambia el estado a Cancelada.
        /// </remarks>
        public async Task CancelAsync(
            string accountNumber,
            CancellationToken cancellationToken = default)
        {
            string? adminId = _currentUserService.UserId;
            if (string.IsNullOrWhiteSpace(adminId))
            {
                throw new InvalidOperationException("No se pudo identificar al administrador autenticado.");
            }

            string secondaryLast4 = GetLastFourDigits(accountNumber);
            string primaryLast4 = "----";
            decimal transferredAmount = 0m;

            try
            {
                await _unitOfWork.ExecuteInTransactionAsync(async () =>
                {
                    SavingsAccount account = EnsureCancellable(
                        await GetAccountByNumberOrThrowAsync(
                            accountNumber,
                            cancellationToken,
                            tracked: true));

                    SavingsAccount primary = await GetActivePrimaryOrThrowAsync(
                        account.ClientId,
                        cancellationToken,
                        tracked: true);

                    decimal amount = decimal.Round(
                        account.Balance,
                        2,
                        MidpointRounding.AwayFromZero);

                    if (amount > 0m)
                    {
                        DateTime occurredAt = DateTime.UtcNow;

                        account.Balance = 0m;
                        primary.Balance = decimal.Round(
                            primary.Balance + amount,
                            2,
                            MidpointRounding.AwayFromZero);

                        account.Transactions.Add(new Transaction
                        {
                            Amount = amount,
                            Type = TransactionType.Debit,
                            Status = TransactionStatus.Approved,
                            Operation = OperationType.AccountCancellation,
                            Origin = account.AccountNumber,
                            Beneficiary = primary.AccountNumber,
                            ResponsibleUserId = adminId,
                            CreatedAt = occurredAt
                        });

                        primary.Transactions.Add(new Transaction
                        {
                            Amount = amount,
                            Type = TransactionType.Credit,
                            Status = TransactionStatus.Approved,
                            Operation = OperationType.AccountCancellation,
                            Origin = account.AccountNumber,
                            Beneficiary = primary.AccountNumber,
                            ResponsibleUserId = adminId,
                            CreatedAt = occurredAt
                        });
                    }

                    account.Status = AccountStatus.Cancelled;

                    secondaryLast4 = GetLastFourDigits(account.AccountNumber);
                    primaryLast4 = GetLastFourDigits(primary.AccountNumber);
                    transferredAmount = amount;

                    await _unitOfWork.SaveChangesAsync();
                });

                _logger.LogInformation(
                    "Cuenta secundaria cancelada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                    "Cuenta=****{AccountLast4}, Principal=****{PrimaryLast4}, MontoTransferido={Amount}, Resultado=OK.",
                    adminId,
                    _currentUserService.Role,
                    _currentUserService.CorrelationId,
                    secondaryLast4,
                    primaryLast4,
                    transferredAmount);
            }
            catch (BusinessException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Cancelación de cuenta rechazada. Admin={AdminId}, Rol={Role}, CorrelationId={CorrelationId}, " +
                    "Cuenta=****{AccountLast4}, Motivo={Reason}.",
                    adminId,
                    _currentUserService.Role,
                    _currentUserService.CorrelationId,
                    secondaryLast4,
                    exception.Message);

                throw;
            }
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

        private static int NormalizePage(int page)
            => page < MinPage ? MinPage : page;

        private static int NormalizePageSize(int pageSize)
            => pageSize is < 1 or > PaginationDefaults.MaxPageSize
                ? PaginationDefaults.MaxPageSize
                : pageSize;

        private async Task<SavingsAccount> GetAccountByNumberOrThrowAsync(
            string accountNumber,
            CancellationToken cancellationToken,
            bool tracked = false)
        {
            string normalized = string.IsNullOrWhiteSpace(accountNumber)
                ? string.Empty
                : accountNumber.Trim();

            if (!IsNineDigitNumber(normalized))
            {
                throw new BusinessException(SavingsAccountErrorMessages.AccountNotFound);
            }

            SavingsAccount? account = tracked
                ? await _savingsAccounts.GetTrackedByAccountNumberAsync(normalized, cancellationToken)
                : await _savingsAccounts.GetByAccountNumberAsync(normalized, cancellationToken);

            return account ?? throw new BusinessException(SavingsAccountErrorMessages.AccountNotFound);
        }

        private static bool IsNineDigitNumber(string value)
            => value.Length == 9 && value.All(character => character is >= '0' and <= '9');

        private async Task<SavingsAccount> GetActivePrimaryOrThrowAsync(
            string clientId,
            CancellationToken cancellationToken,
            bool tracked = false)
        {
            SavingsAccount? primary = tracked
                ? await _savingsAccounts.GetTrackedActivePrimaryByClientAsync(clientId, cancellationToken)
                : await _savingsAccounts.GetActivePrimaryByClientAsync(clientId, cancellationToken);

            return primary ?? throw new BusinessException(
                SavingsAccountErrorMessages.ClientWithoutActivePrimaryAccount);
        }

        private static SavingsAccount EnsureCancellable(SavingsAccount account)
        {
            if (account.Status == AccountStatus.Cancelled)
            {
                throw new BusinessException(SavingsAccountErrorMessages.AccountAlreadyCancelled);
            }

            if (account.Type == AccountType.Primary)
            {
                throw new BusinessException(SavingsAccountErrorMessages.PrimaryAccountCannotBeCancelled);
            }

            return account;
        }

        private async Task<string> GetClientFullNameAsync(
            string clientId,
            CancellationToken cancellationToken)
        {
            IReadOnlyDictionary<string, string> names = await _userQueryService.GetNamesByIdsAsync(
                [clientId],
                cancellationToken);

            return names.TryGetValue(clientId, out string? fullName)
                ? fullName
                : string.Empty;
        }

        private static string GetLastFourDigits(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "----";
            }

            string normalized = value.Trim();
            return normalized.Length <= 4 ? normalized : normalized[^4..];
        }
    }
}