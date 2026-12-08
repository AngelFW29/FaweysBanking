using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;

namespace FaweysBankingApp.Core.Application.Services;

public class ClientService : IClientService
{
    private readonly IGenericRepository<SavingsAccount> _accounts;
    private readonly IGenericRepository<Loan> _loans;
    private readonly IGenericRepository<CreditCard> _cards;
    private readonly IGenericRepository<Beneficiary> _beneficiaries;
    private readonly IUserLookupService _userLookup;
    private readonly IUnitOfWork _uow;

    public ClientService(
        IGenericRepository<SavingsAccount> accounts,
        IGenericRepository<Loan> loans,
        IGenericRepository<CreditCard> cards,
        IGenericRepository<Beneficiary> beneficiaries,
        IUserLookupService userLookup,
        IUnitOfWork uow)
    {
        _accounts = accounts;
        _loans = loans;
        _cards = cards;
        _beneficiaries = beneficiaries;
        _userLookup = userLookup;
        _uow = uow;
    }

    public async Task<ClientHomeDto> GetHomeAsync(string clientId)
    {
        var accounts = await _accounts.FindAsync(a => a.ClientId == clientId && a.Status == AccountStatus.Active);
        var loans = await _loans.FindAsync(l => l.ClientId == clientId && l.Status == LoanStatus.Active, default, l => l.Installments);
        var cards = await _cards.FindAsync(c => c.ClientId == clientId && c.Status == CardStatus.Active);

        return new ClientHomeDto
        {
            Accounts = accounts.Select(a => new ClientAccountDto
            {
                AccountNumber = a.AccountNumber,
                Balance = a.Balance,
                Type = a.Type == AccountType.Primary ? "Principal" : "Secundaria",
                Status = a.Status.ToString()
            }).ToList(),
            Loans = loans.Select(l => new ClientLoanDto
            {
                LoanNumber = l.LoanNumber,
                CapitalAmount = l.CapitalAmount,
                PendingAmount = l.Installments.Sum(i => i.PendingAmount),
                Status = l.Status.ToString(),
                PaidInstallments = l.Installments.Count(i => i.PaymentStatus == InstallmentPaymentStatus.Paid),
                TotalInstallments = l.Installments.Count
            }).ToList(),
            Cards = cards.Select(c => new ClientCardDto
            {
                MaskedNumber = "****" + c.CardNumber[^4..],
                CreditLimit = c.CreditLimit,
                CurrentDebt = c.CurrentDebt,
                AvailableCredit = c.CreditLimit - c.CurrentDebt,
                Status = c.Status.ToString()
            }).ToList()
        };
    }

    // ---------------- Beneficiarios ----------------
    public async Task<List<ClientBeneficiaryDto>> GetBeneficiariesAsync(string clientId)
    {
        var list = await _beneficiaries.FindAsync(b => b.ClientId == clientId, default, b => b.BeneficiaryAccount!);
        var result = new List<ClientBeneficiaryDto>(list.Count);
        foreach (var b in list)
        {
            var acc = b.BeneficiaryAccount!;
            var name = await _userLookup.GetFullNameAsync(acc.ClientId) ?? acc.ClientId;
            result.Add(new ClientBeneficiaryDto
            {
                Id = b.Id,
                AccountNumber = acc.AccountNumber,
                BeneficiaryName = name
            });
        }
        return result;
    }

    public async Task AddBeneficiaryAsync(string clientId, string accountNumber)
    {
        if (string.IsNullOrWhiteSpace(accountNumber))
            throw new BusinessException("Debe indicar el número de cuenta.");

        var found = await _accounts.FindAsync(a => a.AccountNumber == accountNumber);
        var target = found.FirstOrDefault();
        if (target is null)
            throw new BusinessException("El número de cuenta no existe.");
        if (target.Status != AccountStatus.Active)
            throw new BusinessException("La cuenta del beneficiario no está activa.");
        if (target.ClientId == clientId)
            throw new BusinessException("No puede agregar una cuenta propia como beneficiario.");

        var existing = await _beneficiaries.FindAsync(b => b.ClientId == clientId && b.BeneficiaryAccountId == target.Id);
        if (existing.Count > 0)
            throw new BusinessException("Ya existe un beneficiario con esa cuenta.");

        await _beneficiaries.AddAsync(new Beneficiary
        {
            ClientId = clientId,
            BeneficiaryAccountId = target.Id
        });
        await _uow.SaveChangesAsync();
    }

    public async Task RemoveBeneficiaryAsync(string clientId, int beneficiaryId)
    {
        var ben = await _beneficiaries.GetByIdAsync(beneficiaryId);
        if (ben is null || ben.ClientId != clientId)
            throw new BusinessException("El beneficiario no existe o no le pertenece.");
        await _beneficiaries.DeleteAsync(ben);
        await _uow.SaveChangesAsync();
    }
}