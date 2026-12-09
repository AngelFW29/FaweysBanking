using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IGenericRepository<Commerce> _commerces;
    private readonly IGenericRepository<CreditCard> _creditCards;
    private readonly IGenericRepository<CardConsumption> _consumptions;
    private readonly IGenericRepository<SavingsAccount> _accounts;
    private readonly IGenericRepository<Transaction> _transactions;
    private readonly ICvcService _cvcService;
    private readonly IUnitOfWork _uow;
    private readonly IEmailService _emailService;
    private readonly IUserLookupService _userLookup;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IGenericRepository<Commerce> commerces,
        IGenericRepository<CreditCard> creditCards,
        IGenericRepository<CardConsumption> consumptions,
        IGenericRepository<SavingsAccount> accounts,
        IGenericRepository<Transaction> transactions,
        ICvcService cvcService,
        IUnitOfWork uow,
        IEmailService emailService,
        IUserLookupService userLookup,
        ILogger<PaymentService> logger)
    {
        _commerces = commerces;
        _creditCards = creditCards;
        _consumptions = consumptions;
        _accounts = accounts;
        _transactions = transactions;
        _cvcService = cvcService;
        _uow = uow;
        _emailService = emailService;
        _userLookup = userLookup;
        _logger = logger;
    }

    // ---------------- PROCESAR PAGO ----------------
    public async Task ProcessPaymentAsync(int commerceId, HermesPaymentRequest request)
    {
        if (request.TransactionAmount <= 0)
            throw new BusinessException("El monto de la transacción debe ser mayor que cero.");

        // 1) Comercio existe y está activo
        var commerce = await _commerces.GetByIdAsync(commerceId)
            ?? throw new NotFoundException("El comercio no existe.");
        if (!commerce.IsActive)
            throw new BusinessException("El comercio se encuentra inactivo.");
        if (string.IsNullOrWhiteSpace(commerce.UserId))
            throw new BusinessException("El comercio no tiene un usuario asociado.");

        // 2) Tarjeta por número
        var cardResults = await _creditCards.FindAsync(c => c.CardNumber == request.CardNumber);
        var card = cardResults.FirstOrDefault();
        if (card is null)
            throw new BusinessException("El número de tarjeta ingresado no corresponde a una tarjeta válida.");
        if (card.Status != CardStatus.Active)
            throw new BusinessException("La tarjeta se encuentra inactiva.");

        // 3) Expiración de la tarjeta
        if (IsExpired(card.ExpirationDate, DateTime.Today))
            throw await RejectAndThrowAsync(card, commerceId, request.TransactionAmount,
                "La tarjeta se encuentra vencida.");

        if (!MatchesExpiration(card.ExpirationDate, request.MonthExpirationCard, request.YearExpirationCard))
            throw await RejectAndThrowAsync(card, commerceId, request.TransactionAmount,
                "Los datos de expiración no coinciden con la tarjeta.");

        // 4) CVC por hash
        if (!_cvcService.Verify(request.Cvc, card.CvcHash))
            throw await RejectAndThrowAsync(card, commerceId, request.TransactionAmount,
                "El CVC ingresado es incorrecto.");

        // 5) Crédito disponible
        var amount = Math.Round(request.TransactionAmount, 2);
        var available = card.CreditLimit - card.CurrentDebt;
        if (amount > available)
            throw await RejectAndThrowAsync(card, commerceId, amount,
                "El monto de la transacción excede el crédito disponible de la tarjeta.");

        // 6) Cuenta principal del comercio
        var commerceAccounts = await _accounts.FindAsync(a =>
            a.ClientId == commerce.UserId &&
            a.Type == AccountType.Primary &&
            a.Status == AccountStatus.Active);
        var commerceAccount = commerceAccounts.FirstOrDefault()
            ?? throw new BusinessException("El comercio no tiene una cuenta principal activa para recibir el pago.");

        // 7) Ejecución atómica
        await _uow.ExecuteInTransactionAsync(async () =>
        {
            card.CurrentDebt = Math.Round(card.CurrentDebt + amount, 2);
            commerceAccount.Balance = Math.Round(commerceAccount.Balance + amount, 2);

            await _creditCards.UpdateAsync(card);
            await _accounts.UpdateAsync(commerceAccount);

            await _consumptions.AddAsync(new CardConsumption
            {
                CreditCardId = card.Id,
                CommerceId = commerceId,
                Amount = amount,
                Status = ConsumptionStatus.Approved
            });

            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = OperationType.CommercePayment,
                Origin = "****" + card.CardNumber[^4..],
                Beneficiary = commerceAccount.AccountNumber,
                ResponsibleUserId = commerce.UserId,
                SavingsAccountId = commerceAccount.Id
            });
        });

        _logger.LogInformation(
            "Pago HermesPay comercio {CommerceId} tarjeta ****{Last4} monto {Amount}",
            commerceId, card.CardNumber[^4..], amount);

        // 8) Correos (después del commit, no bloquean la transacción)
        await NotifyClientAsync(card, commerce, amount);
        await NotifyCommerceAsync(commerce, card, amount);
    }

    // ---------------- LISTAR TRANSACCIONES ----------------
    public async Task<HermesTransactionsDto> GetTransactionsAsync(int commerceId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = pageSize <= 0 ? 20 : Math.Min(pageSize, 20);

        var commerce = await _commerces.GetByIdAsync(commerceId)
            ?? throw new NotFoundException("El comercio no existe.");

        var all = await _consumptions.FindAsync(c => c.CommerceId == commerceId);
        var ordered = all.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).ToList();
        var total = ordered.Count;
        var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();

        // Cargar tarjetas asociadas en un solo paso
        var cardIds = paged.Select(c => c.CreditCardId).Distinct().ToList();
        var cards = new Dictionary<int, CreditCard>();
        foreach (var cid in cardIds)
        {
            var c = await _creditCards.GetByIdAsync(cid);
            if (c is not null) cards[cid] = c;
        }

        return new HermesTransactionsDto
        {
            Page = page,
            PageSize = pageSize,
            TotalRecords = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            CommerceId = commerceId,
            CommerceName = commerce.Name,
            Data = paged.Select(c => new HermesTransactionDto
            {
                Id = c.Id.ToString(),
                TransactionDate = c.CreatedAt,
                Amount = c.Amount,
                CardLastFourDigits = cards.TryGetValue(c.CreditCardId, out var card)
                    ? card.CardNumber[^4..]
                    : "****",
                Status = c.Status == ConsumptionStatus.Approved ? "APROBADO" : "RECHAZADO"
            }).ToList()
        };
    }

    // ---------------- HELPERS ----------------
    private async Task<BusinessException> RejectAndThrowAsync(
        CreditCard card, int commerceId, decimal amount, string message)
    {
        await _consumptions.AddAsync(new CardConsumption
        {
            CreditCardId = card.Id,
            CommerceId = commerceId,
            Amount = Math.Round(amount, 2),
            Status = ConsumptionStatus.Rejected
        });
        await _uow.SaveChangesAsync();
        _logger.LogWarning("Pago HermesPay rechazado: {Message} tarjeta ****{Last4}", message, card.CardNumber[^4..]);
        return new BusinessException(message);
    }

    private static bool IsExpired(string expirationDate, DateTime today)
    {
        var parts = expirationDate.Split('/');
        if (parts.Length != 2) return true;
        if (!int.TryParse(parts[0], out var month)) return true;
        if (!int.TryParse(parts[1], out var yearSuffix)) return true;
        var year = 2000 + yearSuffix;

        if (year < today.Year) return true;
        if (year == today.Year && month < today.Month) return true;
        return false;
    }

    private static bool MatchesExpiration(string cardExpiration, string reqMonth, string reqYear)
    {
        var parts = cardExpiration.Split('/');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out var cardMonth)) return false;
        if (!int.TryParse(parts[1], out var cardYearSuffix)) return false;
        var cardYear = 2000 + cardYearSuffix;

        if (!int.TryParse(reqMonth, out var reqM)) return false;
        if (!int.TryParse(reqYear, out var reqYNum)) return false;
        var reqY = reqYear.Length == 2 ? 2000 + reqYNum : reqYNum;

        return cardMonth == reqM && cardYear == reqY;
    }

    private async Task NotifyClientAsync(CreditCard card, Commerce commerce, decimal amount)
    {
        try
        {
            var email = await _userLookup.GetEmailAsync(card.ClientId);
            if (string.IsNullOrWhiteSpace(email)) return;
            await _emailService.SendAsync(email,
                $"Pago realizado en {commerce.Name}",
                $"Se debitó RD${amount:N2} de su tarjeta ****{card.CardNumber[^4..]} en {commerce.Name}. Deuda actual: RD${card.CurrentDebt:N2}.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar correo al cliente {ClientId}", card.ClientId);
        }
    }

    private async Task NotifyCommerceAsync(Commerce commerce, CreditCard card, decimal amount)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(commerce.Email)) return;
            await _emailService.SendAsync(commerce.Email,
                $"Pago recibido - Hermes Pay",
                $"Se acreditó RD${amount:N2} en su cuenta por un pago con tarjeta ****{card.CardNumber[^4..]}.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo enviar correo al comercio {CommerceId}", commerce.Id);
        }
    }
}