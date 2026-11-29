using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services;

public class BankingService : IBankingService
{
    private readonly IGenericRepository<SavingsAccount> _accounts;
    private readonly IGenericRepository<Transaction> _transactions;
    private readonly IGenericRepository<Beneficiary> _beneficiaries;
    private readonly IGenericRepository<CreditCard> _creditCards;

    private readonly IUnitOfWork _uow;
    private readonly IEmailService _emailService;
    private readonly IUserLookupService _userLookup;
    private readonly ILogger<BankingService> _logger;

    public BankingService(
        IGenericRepository<SavingsAccount> accounts,
        IGenericRepository<Transaction> transactions,
        IGenericRepository<Beneficiary> beneficiaries,
            IGenericRepository<CreditCard> creditCards,  

        IUnitOfWork uow,
        IEmailService emailService,
        IUserLookupService userLookup,
        ILogger<BankingService> logger)
    {
        _accounts = accounts;
        _transactions = transactions;
        _beneficiaries = beneficiaries;
        _creditCards = creditCards;              
        _uow = uow;
        _emailService = emailService;
        _userLookup = userLookup;
        _logger = logger;
    }

    // ---------------- DEPÓSITO ----------------
    public async Task<PreviewDto> PreviewDepositAsync(CashierAccountRequest r)
    {
        var account = await GetActiveAccountOrThrowAsync(r.AccountNumber, "destino");
        if (r.Amount <= 0) throw new BusinessException("El monto a depositar debe ser mayor que cero.");
        var fullName = await _userLookup.GetFullNameAsync(account.ClientId) ?? account.ClientId;
        return new PreviewDto
        {
            Message = "¿Está seguro que desea realizar este depósito?",
            Lines =
            [
                new("Titular de la cuenta", fullName),
                new("Número de cuenta destino", account.AccountNumber),
                new("Monto a depositar", $"RD${r.Amount:N2}")
            ]
        };
    }

    public async Task<OpResult> DepositAsync(CashierAccountRequest r)
    {
        var account = await GetActiveAccountOrThrowAsync(r.AccountNumber, "destino");
        if (r.Amount <= 0) throw new BusinessException("El monto a depositar debe ser mayor que cero.");
        var amount = Math.Round(r.Amount, 2);

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            account.Balance += amount;
            await _accounts.UpdateAsync(account);
            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = OperationType.Deposit,
                Origin = "Depósito en efectivo",
                Beneficiary = account.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = account.Id
            });
        });
        _logger.LogInformation("Depósito ****{Last4} monto {Amount} cajero {Cashier}",
            account.AccountNumber[^4..], amount, r.CashierId);

        var ok = await TrySendAsync(account.ClientId,
            $"Depósito a su cuenta {account.AccountNumber[^4..]}",
            $"Se realizó un depósito de RD${amount:N2} a su cuenta.");
        return new OpResult(!ok);
    }

    // ---------------- RETIRO ----------------
    public async Task<PreviewDto> PreviewWithdrawAsync(CashierAccountRequest r)
    {
        var account = await GetActiveAccountOrThrowAsync(r.AccountNumber, "origen");
        if (r.Amount <= 0) throw new BusinessException("El monto a retirar debe ser mayor que cero.");

        if (account.Balance < r.Amount)
        {
            var rejectedAmount = Math.Round(r.Amount, 2);
            await _transactions.AddAsync(new Transaction
            {
                Amount = rejectedAmount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Rejected,
                Operation = OperationType.Withdrawal,
                Origin = account.AccountNumber,
                Beneficiary = account.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = account.Id
            });
            await _uow.SaveChangesAsync();

            _logger.LogWarning("Retiro rechazado por saldo insuficiente ****{Last4} monto {Amount} cajero {Cashier}",
                account.AccountNumber[^4..], rejectedAmount, r.CashierId);

            throw new BusinessException("El monto ingresado excede el saldo disponible de la cuenta.");
        }

        var fullName = await _userLookup.GetFullNameAsync(account.ClientId) ?? account.ClientId;
        return new PreviewDto
        {
            Message = "¿Está seguro que desea realizar este retiro?",
            Lines =
            [
                new("Titular de la cuenta", fullName),
            new("Número de cuenta origen", account.AccountNumber),
            new("Monto a retirar", $"RD${r.Amount:N2}")
            ]
        };
    }

    public async Task<OpResult> WithdrawAsync(CashierAccountRequest r)
    {
        var account = await GetActiveAccountOrThrowAsync(r.AccountNumber, "origen");
        if (r.Amount <= 0) throw new BusinessException("El monto a retirar debe ser mayor que cero.");
        var amount = Math.Round(r.Amount, 2);

        if (account.Balance < amount)
        {
            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Rejected,
                Operation = OperationType.Withdrawal,
                Origin = account.AccountNumber,
                Beneficiary = account.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = account.Id
            });
            await _uow.SaveChangesAsync();
            throw new BusinessException("El monto ingresado excede el saldo disponible de la cuenta.");
        }

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            account.Balance -= amount;
            await _accounts.UpdateAsync(account);
            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Approved,
                Operation = OperationType.Withdrawal,
                Origin = account.AccountNumber,
                Beneficiary = account.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = account.Id
            });
        });
        _logger.LogInformation("Retiro ****{Last4} monto {Amount} cajero {Cashier}",
            account.AccountNumber[^4..], amount, r.CashierId);

        var ok = await TrySendAsync(account.ClientId,
            $"Retiro de su cuenta {account.AccountNumber[^4..]}",
            $"Se realizó un retiro de RD${amount:N2} de su cuenta.");
        return new OpResult(!ok);
    }

    // ---------------- TRANSFERENCIAS ----------------
    public async Task<PreviewDto> PreviewTransferAsync(TransferRequest r)
    {
        var (from, to, amount) = await ValidateTransferAsync(r);
        var fromName = await _userLookup.GetFullNameAsync(from.ClientId) ?? from.ClientId;
        var toName = await _userLookup.GetFullNameAsync(to.ClientId) ?? to.ClientId;
        return new PreviewDto
        {
            Message = "¿Está seguro que desea realizar esta transacción?",
            Lines =
            [
                new("Titular de la cuenta origen", fromName),
                new("Cuenta origen", from.AccountNumber),
                new("Titular de la cuenta destino", toName),
                new("Cuenta destino", to.AccountNumber),
                new("Monto a transferir", $"RD${amount:N2}")
            ]
        };
    }

    public async Task<OpResult> TransferAsync(TransferRequest r)
    {
        var (from, to, amount) = await ValidateTransferAsync(r);

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            from.Balance -= amount;
            to.Balance += amount;
            await _accounts.UpdateAsync(from);
            await _accounts.UpdateAsync(to);

            var op = r.Mode == TransferMode.Own ? OperationType.OwnTransfer : OperationType.ThirdPartyTransfer;

            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Approved,
                Operation = op,
                Origin = from.AccountNumber,
                Beneficiary = to.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = from.Id
            });
            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Credit,
                Status = TransactionStatus.Approved,
                Operation = op,
                Origin = from.AccountNumber,
                Beneficiary = to.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = to.Id
            });
        });

        _logger.LogInformation("Transferencia {Mode} ****{F} -> ****{T} monto {Amount}",
            r.Mode, from.AccountNumber[^4..], to.AccountNumber[^4..], amount);

        var ok = true;
        ok &= await TrySendAsync(from.ClientId,
            $"Transferencia realizada desde {from.AccountNumber[^4..]}",
            $"Se debitó RD${amount:N2} de su cuenta {from.AccountNumber} hacia {to.AccountNumber}.");
        ok &= await TrySendAsync(to.ClientId,
            $"Transferencia recibida en {to.AccountNumber[^4..]}",
            $"Se acreditó RD${amount:N2} en su cuenta {to.AccountNumber} desde {from.AccountNumber}.");
        return new OpResult(!ok);
    }

    private async Task<(SavingsAccount From, SavingsAccount To, decimal Amount)> ValidateTransferAsync(TransferRequest r)
    {
        if (r.Amount <= 0) throw new BusinessException("El monto debe ser mayor que cero.");
        var amount = Math.Round(r.Amount, 2);

        var from = await GetActiveAccountOrThrowAsync(r.FromAccount, "origen");
        if (!string.IsNullOrWhiteSpace(r.ActorUserId) && from.ClientId != r.ActorUserId)
            throw new BusinessException("La cuenta origen no pertenece al cliente autenticado.");

        SavingsAccount? to;
        if (r.Mode == TransferMode.Beneficiary)
        {
            if (r.BeneficiaryId is null)
                throw new BusinessException("Debe seleccionar un beneficiario.");
            var ben = await _beneficiaries.GetByIdAsync(r.BeneficiaryId.Value, default, b => b.BeneficiaryAccount!);
            if (ben is null || ben.ClientId != r.ActorUserId)
                throw new BusinessException("El beneficiario no existe o no le pertenece.");
            to = ben.BeneficiaryAccount;
        }
        else
        {
            var found = await _accounts.FindAsync(a => a.AccountNumber == r.ToAccount);
            to = found.FirstOrDefault();
        }
        if (to is null || to.Status != AccountStatus.Active)
            throw new BusinessException("La cuenta destino no existe o no está activa.");
        if (from.Id == to.Id)
            throw new BusinessException("La cuenta origen y destino no pueden ser la misma.");
        if (r.Mode == TransferMode.Own && from.ClientId != to.ClientId)
            throw new BusinessException("En transferencia entre cuentas propias, ambas cuentas deben ser del mismo cliente.");

        if (from.Balance < amount)
        {
            await _transactions.AddAsync(new Transaction
            {
                Amount = amount,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Rejected,
                Operation = r.Mode == TransferMode.Own ? OperationType.OwnTransfer : OperationType.ThirdPartyTransfer,
                Origin = from.AccountNumber,
                Beneficiary = to.AccountNumber,
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = from.Id
            });
            await _uow.SaveChangesAsync();
            throw new BusinessException("Fondos insuficientes en la cuenta origen.");
        }

        return (from, to, amount);
    }

    // ---------------- PAGO A TARJETA DE CRÉDITO ----------------
    public async Task<PreviewDto> PreviewPayCardAsync(PayCardRequest r)
    {
        var from = await GetActiveAccountOrThrowAsync(r.FromAccount, "origen");
        if (r.Amount <= 0) throw new BusinessException("El monto a pagar debe ser mayor que cero.");

        var card = await GetCardOrThrowAsync(r);
        if (card.CurrentDebt <= 0)
            throw new BusinessException("La tarjeta seleccionada no tiene deuda pendiente.");

        var effective = Math.Round(Math.Min(r.Amount, card.CurrentDebt), 2);
        if (from.Balance < effective)
        {
            // Registrar intento rechazado
            await _transactions.AddAsync(new Transaction
            {
                Amount = effective,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Rejected,
                Operation = OperationType.CreditCardPayment,
                Origin = from.AccountNumber,
                Beneficiary = "****" + card.CardNumber[^4..],
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = from.Id
            });
            await _uow.SaveChangesAsync();
            throw new BusinessException("El monto ingresado excede el saldo disponible de la cuenta.");
        }

        var fromName = await _userLookup.GetFullNameAsync(from.ClientId) ?? from.ClientId;
        var cardOwnerName = await _userLookup.GetFullNameAsync(card.ClientId) ?? card.ClientId;

        return new PreviewDto
        {
            Message = "¿Está seguro que desea realizar este pago?",
            Lines =
            [
                new("Titular de la cuenta origen", fromName),
            new("Número de cuenta origen", from.AccountNumber),
            new("Titular de la tarjeta", cardOwnerName),
            new("Tarjeta destino", "****" + card.CardNumber[^4..]),
            new("Monto ingresado", $"RD${r.Amount:N2}"),
            new("Monto efectivo a pagar", $"RD${effective:N2}")
            ]
        };
    }

    public async Task<OpResult> PayCardAsync(PayCardRequest r)
    {
        var from = await GetActiveAccountOrThrowAsync(r.FromAccount, "origen");
        if (r.Amount <= 0) throw new BusinessException("El monto a pagar debe ser mayor que cero.");

        var card = await GetCardOrThrowAsync(r);
        if (card.CurrentDebt <= 0)
            throw new BusinessException("La tarjeta seleccionada no tiene deuda pendiente.");

        var effective = Math.Round(Math.Min(r.Amount, card.CurrentDebt), 2);
        if (from.Balance < effective)
            throw new BusinessException("El monto ingresado excede el saldo disponible de la cuenta.");

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            from.Balance -= effective;
            card.CurrentDebt -= effective;
            await _accounts.UpdateAsync(from);
            await _creditCards.UpdateAsync(card);

            await _transactions.AddAsync(new Transaction
            {
                Amount = effective,
                Type = TransactionType.Debit,
                Status = TransactionStatus.Approved,
                Operation = OperationType.CreditCardPayment,
                Origin = from.AccountNumber,
                Beneficiary = "****" + card.CardNumber[^4..],
                ResponsibleUserId = r.CashierId,
                SavingsAccountId = from.Id
            });
        });

        _logger.LogInformation("Pago tarjeta ****{Card} desde ****{Acc} monto {Amount} cajero {Cashier}",
            card.CardNumber[^4..], from.AccountNumber[^4..], effective, r.CashierId);

        var ok = await TrySendAsync(card.ClientId,
            $"Pago recibido en su tarjeta ****{card.CardNumber[^4..]}",
            $"Se acreditó un pago de RD${effective:N2} a su tarjeta. Deuda actual: RD${card.CurrentDebt:N2}.");
        if (from.ClientId != card.ClientId)
            ok &= await TrySendAsync(from.ClientId,
                $"Pago realizado a la tarjeta ****{card.CardNumber[^4..]}",
                $"Se debitó RD${effective:N2} de su cuenta {from.AccountNumber}.");

        return new OpResult(!ok);
    }

    private async Task<CreditCard> GetCardOrThrowAsync(PayCardRequest r)
    {
        CreditCard? card;
        if (r.CardId.HasValue)
            card = await _creditCards.GetByIdAsync(r.CardId.Value);
        else
        {
            var found = await _creditCards.FindAsync(c => c.CardNumber == r.CardNumber);
            card = found.FirstOrDefault();
        }
        if (card is null) throw new BusinessException("El número de tarjeta ingresado no corresponde a una tarjeta válida.");
        if (card.Status != CardStatus.Active) throw new BusinessException("La tarjeta seleccionada no está activa.");
        return card;
    }

    // ---------------- HELPERS ----------------
    private async Task<SavingsAccount> GetActiveAccountOrThrowAsync(string number, string role)
    {
        if (string.IsNullOrWhiteSpace(number)) throw new BusinessException($"Debe indicar la cuenta {role}.");
        var found = await _accounts.FindAsync(a => a.AccountNumber == number);
        var acc = found.FirstOrDefault();
        if (acc is null) throw new BusinessException($"La cuenta {role} no existe.");
        if (acc.Status != AccountStatus.Active) throw new BusinessException($"La cuenta {role} no está activa.");
        return acc;
    }

    private async Task<bool> TrySendAsync(string clientId, string subject, string body)
    {
        try
        {
            var email = await _userLookup.GetEmailAsync(clientId);
            if (string.IsNullOrWhiteSpace(email)) return true;
            return await _emailService.TrySendAsync(email, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error enviando correo a {ClientId}", clientId);
            return false;
        }
    }
}