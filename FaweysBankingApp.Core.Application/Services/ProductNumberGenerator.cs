using System.Security.Cryptography;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;

namespace FaweysBankingApp.Core.Application.Services
{
    public class ProductNumberGenerator : IProductNumberGenerator
    {
        private const int NineDigitLength = 9;
        private const int CardLength = 16;
        private const int MaxAttempts = 10;

        private readonly IGenericRepository<SavingsAccount> _savingsAccounts;
        private readonly IGenericRepository<Loan> _loans;
        private readonly IGenericRepository<CreditCard> _creditCards;

        public ProductNumberGenerator(
            IGenericRepository<SavingsAccount> savingsAccounts,
            IGenericRepository<Loan> loans,
            IGenericRepository<CreditCard> creditCards)
        {
            _savingsAccounts = savingsAccounts ?? throw new ArgumentNullException(nameof(savingsAccounts));
            _loans = loans ?? throw new ArgumentNullException(nameof(loans));
            _creditCards = creditCards ?? throw new ArgumentNullException(nameof(creditCards));
        }

        public Task<string> GenerateSavingsAccountNumberAsync(CancellationToken cancellationToken = default)
            => GenerateNineDigitNumberAsync(cancellationToken);

        public Task<string> GenerateLoanNumberAsync(CancellationToken cancellationToken = default)
            => GenerateNineDigitNumberAsync(cancellationToken);

        public async Task<string> GenerateCreditCardNumberAsync(CancellationToken cancellationToken = default)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string candidate = GenerateNumeric(CardLength);

                bool exists = await _creditCards.ExistsAsync(
                    card => card.CardNumber == candidate,
                    cancellationToken);

                if (!exists)
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException(
                "No fue posible generar un número de tarjeta único tras varios intentos. Intente nuevamente.");
        }

        private async Task<string> GenerateNineDigitNumberAsync(CancellationToken cancellationToken)
        {
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string candidate = GenerateNumeric(NineDigitLength);

                bool usedAsAccount = await _savingsAccounts.ExistsAsync(
                    account => account.AccountNumber == candidate,
                    cancellationToken);

                if (usedAsAccount)
                {
                    continue;
                }

                bool usedAsLoan = await _loans.ExistsAsync(
                    loan => loan.LoanNumber == candidate,
                    cancellationToken);

                if (usedAsLoan)
                {
                    continue;
                }

                return candidate;
            }

            throw new InvalidOperationException(
                "No fue posible generar un número de producto único tras varios intentos. Intente nuevamente.");
        }
        protected virtual string GenerateNumeric(int length)
        {
            if (length <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            Span<char> buffer = stackalloc char[length];
            buffer[0] = (char)('1' + RandomNumberGenerator.GetInt32(9));

            for (int i = 1; i < length; i++)
            {
                buffer[i] = (char)('0' + RandomNumberGenerator.GetInt32(10));
            }

            return new string(buffer);
        }
    }
}