using System.Linq.Expressions;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class ProductNumberGeneratorTests
    {
        private sealed class ScriptedProductNumberGenerator : ProductNumberGenerator
        {
            private readonly Queue<string> _scriptedNumbers;

            public ScriptedProductNumberGenerator(
                Queue<string> scriptedNumbers,
                IGenericRepository<SavingsAccount> savingsAccounts,
                IGenericRepository<Loan> loans,
                IGenericRepository<CreditCard> creditCards)
                : base(savingsAccounts, loans, creditCards)
            {
                _scriptedNumbers = scriptedNumbers;
            }

            protected override string GenerateNumeric(int length)
            {
                if (_scriptedNumbers.Count == 0)
                {
                    throw new InvalidOperationException("Script de números agotado.");
                }

                return _scriptedNumbers.Dequeue();
            }
        }

        private static Mock<IGenericRepository<SavingsAccount>> SavingsMock() => new();
        private static Mock<IGenericRepository<Loan>> LoansMock() => new();
        private static Mock<IGenericRepository<CreditCard>> CardsMock() => new();

        private static void SetupExists(Mock<IGenericRepository<SavingsAccount>> savings, bool result)
            => savings
                .Setup(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);

        private static void SetupExists(Mock<IGenericRepository<Loan>> loans, bool result)
            => loans
                .Setup(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);

        private static void SetupExists(Mock<IGenericRepository<CreditCard>> cards, bool result)
            => cards
                .Setup(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(result);

        [Fact]
        public async Task GenerateSavingsAccountNumberAsync_ReturnsNineDigits_FirstDigitNotZero()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();
            SetupExists(savings, false);
            SetupExists(loans, false);

            var sut = new ProductNumberGenerator(savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateSavingsAccountNumberAsync();

            result.Should().MatchRegex("^[1-9][0-9]{8}$");
        }

        [Fact]
        public async Task GenerateLoanNumberAsync_ReturnsNineDigits_FirstDigitNotZero()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();
            SetupExists(savings, false);
            SetupExists(loans, false);

            var sut = new ProductNumberGenerator(savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateLoanNumberAsync();

            result.Should().MatchRegex("^[1-9][0-9]{8}$");
        }

        [Fact]
        public async Task GenerateCreditCardNumberAsync_ReturnsSixteenDigits_FirstDigitNotZero()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();
            SetupExists(cards, false);

            var sut = new ProductNumberGenerator(savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateCreditCardNumberAsync();

            result.Should().MatchRegex("^[1-9][0-9]{15}$");
        }

        [Fact]
        public async Task GenerateSavingsAccountNumberAsync_RetriesWhenUsedAsAccount()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();

            savings
                .SetupSequence(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            SetupExists(loans, false);

            var script = new Queue<string>(["123456789", "123456790"]);
            var sut = new ScriptedProductNumberGenerator(script, savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateSavingsAccountNumberAsync();

            result.Should().Be("123456790");
        }

        [Fact]
        public async Task GenerateSavingsAccountNumberAsync_RetriesWhenUsedAsLoan()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();

            savings
                .SetupSequence(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false)
                .ReturnsAsync(false);

            loans
                .SetupSequence(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<Loan, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            var script = new Queue<string>(["123456789", "123456790"]);
            var sut = new ScriptedProductNumberGenerator(script, savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateSavingsAccountNumberAsync();

            result.Should().Be("123456790");
        }

        [Fact]
        public async Task GenerateLoanNumberAsync_RetriesWhenUsedAsAccount()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();

            savings
                .SetupSequence(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            SetupExists(loans, false);

            var script = new Queue<string>(["223456789", "223456790"]);
            var sut = new ScriptedProductNumberGenerator(script, savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateLoanNumberAsync();

            result.Should().Be("223456790");
        }

        [Fact]
        public async Task GenerateCreditCardNumberAsync_OnlyChecksCards()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();

            cards
                .SetupSequence(r => r.ExistsAsync(
                    It.IsAny<Expression<Func<CreditCard, bool>>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true)
                .ReturnsAsync(false);

            var script = new Queue<string>(["1111222233334444", "1111222233334445"]);
            var sut = new ScriptedProductNumberGenerator(script, savings.Object, loans.Object, cards.Object);

            string result = await sut.GenerateCreditCardNumberAsync();

            result.Should().Be("1111222233334445");
            savings.Verify(r => r.ExistsAsync(
                It.IsAny<Expression<Func<SavingsAccount, bool>>>(),
                It.IsAny<CancellationToken>()), Times.Never);
            loans.Verify(r => r.ExistsAsync(
                It.IsAny<Expression<Func<Loan, bool>>>(),
                It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GenerateSavingsAccountNumberAsync_ThrowsWhenAttemptsAreExhausted()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();
            SetupExists(savings, true);

            var script = new Queue<string>(
                Enumerable.Range(0, 10).Select(index => $"12345678{index}"));

            var sut = new ScriptedProductNumberGenerator(script, savings.Object, loans.Object, cards.Object);

            Func<Task> act = () => sut.GenerateSavingsAccountNumberAsync();

            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task GenerateSavingsAccountNumberAsync_RespectsCancellationToken()
        {
            var savings = SavingsMock();
            var loans = LoansMock();
            var cards = CardsMock();

            var sut = new ProductNumberGenerator(savings.Object, loans.Object, cards.Object);

            using var cts = new CancellationTokenSource();
            cts.Cancel();

            Func<Task> act = () => sut.GenerateSavingsAccountNumberAsync(cts.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}