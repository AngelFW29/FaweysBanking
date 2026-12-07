using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.Services;
using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class SavingsServiceTests
    {
        private sealed class Harness
        {
            public Mock<ISavingsAccountRepository> Repo { get; } = new();
            public Mock<IUnitOfWork> UnitOfWork { get; } = new();
            public Mock<IUserQueryService> Users { get; } = new();
            public Mock<ICurrentUserService> CurrentUser { get; } = new();
            public Mock<IProductNumberGenerator> Numbers { get; } = new();
            public Mock<IClientDebtService> Debts { get; } = new();
            public Mock<ITransactionRepository> Transactions { get; } = new();
            public Mock<IMapper> Mapper { get; } = CreateMapperMock();

            public SavingsService Sut { get; }

            public Harness()
            {
                CurrentUser.SetupGet(current => current.UserId).Returns("admin-1");
                CurrentUser.SetupGet(current => current.Role).Returns("Administrador");
                CurrentUser.SetupGet(current => current.CorrelationId).Returns("corr-1");

                UnitOfWork
                    .Setup(unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()))
                    .Returns<Func<Task>>(action => action());

                UnitOfWork
                    .Setup(unit => unit.SaveChangesAsync())
                    .Returns(Task.CompletedTask);

                Sut = new SavingsService(
                    Repo.Object,
                    Transactions.Object,
                    UnitOfWork.Object,
                    Users.Object,
                    CurrentUser.Object,
                    Numbers.Object,
                    Debts.Object,
                    Mapper.Object,
                    Mock.Of<ILogger<SavingsService>>());
            }
        }

        private static Mock<IMapper> CreateMapperMock()
        {
            var mapper = new Mock<IMapper>();

            mapper
                .Setup(m => m.Map<SavingsAccountDto>(It.IsAny<object>()))
                .Returns<object>(source =>
                {
                    var entity = (SavingsAccount)source;
                    return new SavingsAccountDto
                    {
                        Id = entity.Id,
                        AccountNumber = entity.AccountNumber,
                        ClientId = entity.ClientId,
                        Balance = entity.Balance,
                        Type = entity.Type,
                        Status = entity.Status,
                        CreatedAt = entity.CreatedAt
                    };
                });

            mapper
                .Setup(m => m.Map<SavingsAccount>(It.IsAny<object>()))
                .Returns<object>(source =>
                {
                    var dto = (SaveSavingsAccountDto)source;
                    return new SavingsAccount
                    {
                        AccountNumber = string.Empty,
                        ClientId = dto.ClientId,
                        Balance = dto.InitialBalance
                    };
                });
            mapper
                .Setup(m => m.Map<AccountTransactionDto>(It.IsAny<object>()))
                .Returns<object>(source =>
                {
                    var entity = (Transaction)source;
                    return new AccountTransactionDto
                    {
                        Id = entity.Id,
                        Date = entity.CreatedAt,
                        Amount = entity.Amount,
                        TransactionType = entity.Type,
                        Origin = entity.Origin,
                        Beneficiary = entity.Beneficiary,
                        Status = entity.Status
                    };
                });

            return mapper;
        }

        private static SavingsAccount Account(
            int id, string clientId, AccountType type, AccountStatus status)
            => new()
            {
                Id = id,
                AccountNumber = $"1000000{id:00}",
                ClientId = clientId,
                Type = type,
                Status = status,
                Balance = 100m,
                CreatedAt = DateTime.UtcNow
            };
        private static Transaction Movement(
            int id,
            int accountId,
            decimal amount,
            TransactionType type,
            DateTime createdAt,
            string origin = "100000001",
            string beneficiary = "100000002")
            => new()
            {
                Id = id,
                SavingsAccountId = accountId,
                Amount = amount,
                Type = type,
                Status = TransactionStatus.Approved,
                Operation = OperationType.Deposit,
                Origin = origin,
                Beneficiary = beneficiary,
                CreatedAt = createdAt
            };
        private static void SetupValidClient(Harness harness, string clientId = "c1", bool isActive = true)
        {
            harness.Users
                .Setup(users => users.GetClientByIdAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto
                {
                    ClientId = clientId,
                    FirstName = "Ana",
                    LastName = "Uno",
                    IdCard = "001",
                    Email = "ana@example.com",
                    IsActive = isActive
                });

            harness.Users
                .Setup(users => users.GetAccountHolderByIdAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AccountHolderSummaryDto
                {
                    ClientId = clientId,
                    FullName = "Ana Uno"
                });

            harness.Repo
                .Setup(repo => repo.GetActivePrimaryByClientAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Account(1, clientId, AccountType.Primary, AccountStatus.Active));
        }
        private static void SetupActiveClientWithoutPrimary(Harness harness, string clientId = "c1")
        {
            harness.Users
                .Setup(users => users.GetClientByIdAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto
                {
                    ClientId = clientId,
                    FirstName = "Ana",
                    LastName = "Uno",
                    IdCard = "001",
                    Email = "ana@example.com",
                    IsActive = true
                });

            harness.Users
                .Setup(users => users.GetAccountHolderByIdAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AccountHolderSummaryDto
                {
                    ClientId = clientId,
                    FullName = "Ana Uno"
                });

            harness.Repo
                .Setup(repo => repo.GetActivePrimaryByClientAsync(clientId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);
        }
        [Fact]
        public async Task CreatePrimaryAccountAsync_NegativeAmount_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupActiveClientWithoutPrimary(harness);

            Func<Task> act = () => harness.Sut.CreatePrimaryAccountAsync("c1", -1m, "admin-1");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El balance inicial no puede ser negativo.");

            harness.Repo.Verify(
                repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreatePrimaryAccountAsync_ClientAlreadyHasActivePrimary_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupValidClient(harness);

            Func<Task> act = () => harness.Sut.CreatePrimaryAccountAsync("c1", 100m, "admin-1");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El cliente ya tiene una cuenta de ahorro principal activa.");

            harness.Repo.Verify(
                repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreatePrimaryAccountAsync_WithAmount_CreatesActivePrimaryAndCreditTransaction()
        {
            var harness = new Harness();
            SetupActiveClientWithoutPrimary(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            SavingsAccount? captured = null;
            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .Callback<SavingsAccount, CancellationToken>((account, _) => captured = account)
                .Returns(Task.CompletedTask);

            SavingsAccountDto result = await harness.Sut.CreatePrimaryAccountAsync(
                "c1", 750m, "commerce-creator");

            captured.Should().NotBeNull();
            captured!.AccountNumber.Should().Be("123456789");
            captured.Type.Should().Be(AccountType.Primary);
            captured.Status.Should().Be(AccountStatus.Active);
            captured.Balance.Should().Be(750m);
            captured.CreatedByUserId.Should().Be("commerce-creator");

            captured.Transactions.Should().ContainSingle();
            Transaction transaction = captured.Transactions.Single();
            transaction.Amount.Should().Be(750m);
            transaction.Type.Should().Be(TransactionType.Credit);
            transaction.Status.Should().Be(TransactionStatus.Approved);
            transaction.Operation.Should().Be(OperationType.InitialBalance);
            transaction.Origin.Should().Be("APERTURA");
            transaction.Beneficiary.Should().Be("123456789");
            transaction.ResponsibleUserId.Should().Be("commerce-creator");

            result.ClientFullName.Should().Be("Ana Uno");

            harness.UnitOfWork.Verify(
                unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()), Times.Once);
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task CreatePrimaryAccountAsync_WithZeroAmount_DoesNotCreateTransaction()
        {
            var harness = new Harness();
            SetupActiveClientWithoutPrimary(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            SavingsAccount? captured = null;
            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .Callback<SavingsAccount, CancellationToken>((account, _) => captured = account)
                .Returns(Task.CompletedTask);

            await harness.Sut.CreatePrimaryAccountAsync("c1", 0m, "admin-1");

            captured.Should().NotBeNull();
            captured!.Transactions.Should().BeEmpty();
        }

        [Fact]
        public async Task CreatePrimaryAccountAsync_WithoutCreatedByUserId_UsesCurrentUser()
        {
            var harness = new Harness();
            SetupActiveClientWithoutPrimary(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            SavingsAccount? captured = null;
            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .Callback<SavingsAccount, CancellationToken>((account, _) => captured = account)
                .Returns(Task.CompletedTask);

            await harness.Sut.CreatePrimaryAccountAsync("c1", 10m, null);

            captured.Should().NotBeNull();
            captured!.CreatedByUserId.Should().Be("admin-1");
            captured.Transactions.Single().ResponsibleUserId.Should().Be("admin-1");
        }

        [Fact]
        public async Task GetPagedAsync_WithoutFilters_UsesActiveAndNormalizesPaging()
        {
            var harness = new Harness();

            harness.Repo
                .Setup(repo => repo.GetPagedAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<AccountStatus?>(),
                    It.IsAny<AccountType?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<SavingsAccount>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 0,
                    Data = []
                });

            PagedResult<SavingsAccountDto> result = await harness.Sut.GetPagedAsync(
                new SavingsAccountFilterDto { Page = 0, PageSize = 100 });

            result.Page.Should().Be(1);
            result.PageSize.Should().Be(20);
            harness.Repo.Verify(
                repo => repo.GetPagedAsync(1, 20, null, AccountStatus.Active, null, false,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetPagedAsync_UnknownIdCard_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("999", It.IsAny<CancellationToken>()))
                .ReturnsAsync((ClientSummaryDto?)null);

            Func<Task> act = () => harness.Sut.GetPagedAsync(
                new SavingsAccountFilterDto { IdCard = "999" });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("No existe un cliente registrado con esta cédula.");
        }

        [Fact]
        public async Task GetPagedAsync_ClientWithoutAccounts_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto { ClientId = "c1", IsActive = true });

            harness.Repo
                .Setup(repo => repo.ClientHasAccountsAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            Func<Task> act = () => harness.Sut.GetPagedAsync(
                new SavingsAccountFilterDto { IdCard = "001" });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Este cliente no tiene cuentas de ahorro registradas.");
        }

        [Fact]
        public async Task GetPagedAsync_IdCardWithoutStatus_UsesActiveFirstAndAllStatuses()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto { ClientId = "c1", IsActive = true });

            harness.Repo
                .Setup(repo => repo.ClientHasAccountsAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            harness.Repo
                .Setup(repo => repo.GetPagedAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<AccountStatus?>(),
                    It.IsAny<AccountType?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<SavingsAccount>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 0,
                    Data = []
                });

            await harness.Sut.GetPagedAsync(new SavingsAccountFilterDto { IdCard = "001" });

            harness.Repo.Verify(
                repo => repo.GetPagedAsync(1, 20, "c1", null, null, true,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetPagedAsync_ExplicitStatus_AppliesFilter()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdCardAsync("001", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto { ClientId = "c1", IsActive = true });

            harness.Repo
                .Setup(repo => repo.ClientHasAccountsAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            harness.Repo
                .Setup(repo => repo.GetPagedAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<AccountStatus?>(),
                    It.IsAny<AccountType?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<SavingsAccount>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 0,
                    Data = []
                });

            await harness.Sut.GetPagedAsync(new SavingsAccountFilterDto
            {
                IdCard = "001",
                StatusFilter = SavingsAccountStatusFilter.Cancelled
            });

            harness.Repo.Verify(
                repo => repo.GetPagedAsync(1, 20, "c1", AccountStatus.Cancelled, null, false,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetPagedAsync_ResolvesNamesWithSingleCall()
        {
            var harness = new Harness();

            harness.Repo
                .Setup(repo => repo.GetPagedAsync(
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<AccountStatus?>(),
                    It.IsAny<AccountType?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<SavingsAccount>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 2,
                    Data =
                    [
                        Account(1, "c1", AccountType.Primary, AccountStatus.Active),
                        Account(2, "c2", AccountType.Secondary, AccountStatus.Active)
                    ]
                });

            harness.Users
                .Setup(users => users.GetNamesByIdsAsync(
                    It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string>
                {
                    ["c1"] = "Ana Uno",
                    ["c2"] = "Luis Dos"
                });

            PagedResult<SavingsAccountDto> result = await harness.Sut.GetPagedAsync(
                new SavingsAccountFilterDto());

            result.Data.Should().HaveCount(2);
            result.Data.Select(dto => dto.ClientFullName)
                .Should().BeEquivalentTo(["Ana Uno", "Luis Dos"]);

            harness.Users.Verify(
                users => users.GetNamesByIdsAsync(
                    It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_WithoutClient_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync(null);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Debe seleccionar un cliente para continuar.");
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_InactiveClient_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupValidClient(harness, isActive: false);

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync("c1");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Solo se puede asignar cuentas de ahorro a clientes activos.");
        }

        [Fact]
        public async Task ValidateSelectedClientAsync_WithoutPrimaryAccount_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Users
                .Setup(users => users.GetClientByIdAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ClientSummaryDto { ClientId = "c1", IsActive = true });

            harness.Repo
                .Setup(repo => repo.GetActivePrimaryByClientAsync("c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);

            Func<Task> act = () => harness.Sut.ValidateSelectedClientAsync("c1");

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage(
                    "El cliente debe tener una cuenta de ahorro principal activa antes de asignarle una cuenta secundaria.");
        }

        [Fact]
        public async Task CreateSecondaryAccountAsync_NegativeBalance_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SetupValidClient(harness);

            Func<Task> act = () => harness.Sut.CreateSecondaryAccountAsync(
                new SaveSavingsAccountDto { ClientId = "c1", InitialBalance = -1m });

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("El balance inicial no puede ser negativo.");
        }

        [Fact]
        public async Task CreateSecondaryAccountAsync_WithBalance_CreatesAccountAndCreditTransaction()
        {
            var harness = new Harness();
            SetupValidClient(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            SavingsAccount? captured = null;
            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .Callback<SavingsAccount, CancellationToken>((account, _) => captured = account)
                .Returns(Task.CompletedTask);

            SavingsAccountDto result = await harness.Sut.CreateSecondaryAccountAsync(
                new SaveSavingsAccountDto { ClientId = "c1", InitialBalance = 500m });

            captured.Should().NotBeNull();
            captured!.AccountNumber.Should().Be("123456789");
            captured.Type.Should().Be(AccountType.Secondary);
            captured.Status.Should().Be(AccountStatus.Active);
            captured.CreatedByUserId.Should().Be("admin-1");
            captured.Balance.Should().Be(500m);

            captured.Transactions.Should().ContainSingle();
            Transaction transaction = captured.Transactions.Single();
            transaction.Amount.Should().Be(500m);
            transaction.Type.Should().Be(TransactionType.Credit);
            transaction.Status.Should().Be(TransactionStatus.Approved);
            transaction.Operation.Should().Be(OperationType.InitialBalance);

            result.ClientFullName.Should().Be("Ana Uno");

            harness.UnitOfWork.Verify(
                unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()), Times.Once);
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task CreateSecondaryAccountAsync_WithZeroBalance_DoesNotCreateTransaction()
        {
            var harness = new Harness();
            SetupValidClient(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            SavingsAccount? captured = null;
            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .Callback<SavingsAccount, CancellationToken>((account, _) => captured = account)
                .Returns(Task.CompletedTask);

            await harness.Sut.CreateSecondaryAccountAsync(
                new SaveSavingsAccountDto { ClientId = "c1", InitialBalance = 0m });

            captured.Should().NotBeNull();
            captured!.Transactions.Should().BeEmpty();
        }

        [Fact]
        public async Task CreateSecondaryAccountAsync_WhenPersistFails_DoesNotCommit()
        {
            var harness = new Harness();
            SetupValidClient(harness);

            harness.Numbers
                .Setup(generator => generator.GenerateSavingsAccountNumberAsync(It.IsAny<CancellationToken>()))
                .ReturnsAsync("123456789");

            harness.Repo
                .Setup(repo => repo.AddAsync(It.IsAny<SavingsAccount>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("boom"));

            Func<Task> act = () => harness.Sut.CreateSecondaryAccountAsync(
                new SaveSavingsAccountDto { ClientId = "c1", InitialBalance = 10m });

            await act.Should().ThrowAsync<InvalidOperationException>();
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Never);
        }

        [Fact]
        public async Task GetDetailAsync_InvalidAccountNumber_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            Func<Task> act = () => harness.Sut.GetDetailAsync("123", 1);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La cuenta seleccionada no existe.");
        }

        [Fact]
        public async Task GetDetailAsync_UnknownAccount_ThrowsLiteralMessage()
        {
            var harness = new Harness();

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync("100000002", It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);

            Func<Task> act = () => harness.Sut.GetDetailAsync("100000002", 1);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La cuenta seleccionada no existe.");
        }

        [Fact]
        public async Task GetDetailAsync_NormalizesPagingAndMapsTransactions()
        {
            var harness = new Harness();
            SavingsAccount account = Account(2, "c1", AccountType.Secondary, AccountStatus.Active);
            account.Balance = 250.75m;
            DateTime occurredAt = new(2026, 5, 1, 10, 0, 0, DateTimeKind.Utc);

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync(
                    account.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(account);

            harness.Users
                .Setup(users => users.GetNamesByIdsAsync(
                    It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string> { ["c1"] = "Ana Uno" });

            harness.Transactions
                .Setup(repo => repo.GetPagedByAccountIdAsync(
                    account.Id, 1, 20, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<Transaction>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data =
                    [
                        Movement(10, account.Id, 250.75m, TransactionType.Credit, occurredAt)
                    ]
                });

            SavingsAccountDetailDto result = await harness.Sut.GetDetailAsync(
                account.AccountNumber, page: 0, pageSize: 99);

            result.AccountNumber.Should().Be(account.AccountNumber);
            result.ClientFullName.Should().Be("Ana Uno");
            result.Balance.Should().Be(250.75m);
            result.Type.Should().Be(AccountType.Secondary);
            result.Status.Should().Be(AccountStatus.Active);
            result.Transactions.Page.Should().Be(1);
            result.Transactions.PageSize.Should().Be(20);
            result.Transactions.TotalRecords.Should().Be(1);

            AccountTransactionDto transaction = result.Transactions.Data.Should()
                .ContainSingle().Subject;
            transaction.Id.Should().Be(10);
            transaction.Date.Should().Be(occurredAt);
            transaction.TransactionType.Should().Be(TransactionType.Credit);

            harness.Transactions.Verify(
                repo => repo.GetPagedByAccountIdAsync(
                    account.Id, 1, 20, It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ValidateCancellationAsync_CancelledAccount_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SavingsAccount account = Account(2, "c1", AccountType.Secondary, AccountStatus.Cancelled);

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync(
                    account.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(account);

            Func<Task> act = () => harness.Sut.ValidateCancellationAsync(account.AccountNumber);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("La cuenta seleccionada ya se encuentra cancelada.");
        }

        [Fact]
        public async Task ValidateCancellationAsync_PrimaryAccount_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SavingsAccount account = Account(1, "c1", AccountType.Primary, AccountStatus.Active);

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync(
                    account.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(account);

            Func<Task> act = () => harness.Sut.ValidateCancellationAsync(account.AccountNumber);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage("Las cuentas principales no pueden ser canceladas.");
        }

        [Fact]
        public async Task ValidateCancellationAsync_SecondaryWithoutActivePrimary_ThrowsLiteralMessage()
        {
            var harness = new Harness();
            SavingsAccount secondary = Account(2, "c1", AccountType.Secondary, AccountStatus.Active);

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync(
                    secondary.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondary);

            harness.Repo
                .Setup(repo => repo.GetActivePrimaryByClientAsync(
                    "c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync((SavingsAccount?)null);

            Func<Task> act = () => harness.Sut.ValidateCancellationAsync(secondary.AccountNumber);

            await act.Should()
                .ThrowAsync<BusinessException>()
                .WithMessage(
                    "No es posible cancelar la cuenta porque el cliente no tiene una cuenta principal activa para recibir los fondos.");
        }

        [Fact]
        public async Task ValidateCancellationAsync_ValidSecondary_ReturnsDtoWithClientName()
        {
            var harness = new Harness();
            SavingsAccount secondary = Account(2, "c1", AccountType.Secondary, AccountStatus.Active);
            SavingsAccount primary = Account(1, "c1", AccountType.Primary, AccountStatus.Active);

            harness.Repo
                .Setup(repo => repo.GetByAccountNumberAsync(
                    secondary.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondary);

            harness.Repo
                .Setup(repo => repo.GetActivePrimaryByClientAsync(
                    "c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(primary);

            harness.Users
                .Setup(users => users.GetNamesByIdsAsync(
                    It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string> { ["c1"] = "Ana Uno" });

            SavingsAccountDto result = await harness.Sut.ValidateCancellationAsync(
                secondary.AccountNumber);

            result.AccountNumber.Should().Be(secondary.AccountNumber);
            result.ClientFullName.Should().Be("Ana Uno");
            result.Type.Should().Be(AccountType.Secondary);
            result.Status.Should().Be(AccountStatus.Active);
        }

        [Fact]
        public async Task CancelAsync_WithBalance_TransfersToPrimaryAndCancelsSecondary()
        {
            var harness = new Harness();
            SavingsAccount secondary = Account(2, "c1", AccountType.Secondary, AccountStatus.Active);
            secondary.Balance = 150.555m;
            SavingsAccount primary = Account(1, "c1", AccountType.Primary, AccountStatus.Active);
            primary.Balance = 200.10m;

            harness.Repo
                .Setup(repo => repo.GetTrackedByAccountNumberAsync(
                    secondary.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondary);

            harness.Repo
                .Setup(repo => repo.GetTrackedActivePrimaryByClientAsync(
                    "c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(primary);

            await harness.Sut.CancelAsync(secondary.AccountNumber);

            secondary.Balance.Should().Be(0m);
            primary.Balance.Should().Be(350.66m);
            secondary.Status.Should().Be(AccountStatus.Cancelled);

            secondary.Transactions.Should().ContainSingle();
            Transaction debit = secondary.Transactions.Single();
            debit.Type.Should().Be(TransactionType.Debit);
            debit.Status.Should().Be(TransactionStatus.Approved);
            debit.Operation.Should().Be(OperationType.AccountCancellation);
            debit.Amount.Should().Be(150.56m);
            debit.Origin.Should().Be(secondary.AccountNumber);
            debit.Beneficiary.Should().Be(primary.AccountNumber);
            debit.ResponsibleUserId.Should().Be("admin-1");

            primary.Transactions.Should().ContainSingle();
            Transaction credit = primary.Transactions.Single();
            credit.Type.Should().Be(TransactionType.Credit);
            credit.Status.Should().Be(TransactionStatus.Approved);
            credit.Operation.Should().Be(OperationType.AccountCancellation);
            credit.Amount.Should().Be(150.56m);
            credit.Origin.Should().Be(secondary.AccountNumber);
            credit.Beneficiary.Should().Be(primary.AccountNumber);
            credit.ResponsibleUserId.Should().Be("admin-1");
            credit.CreatedAt.Should().Be(debit.CreatedAt);

            harness.UnitOfWork.Verify(
                unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()), Times.Once);
            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task CancelAsync_WithZeroBalance_CancelsWithoutMovements()
        {
            var harness = new Harness();
            SavingsAccount secondary = Account(2, "c1", AccountType.Secondary, AccountStatus.Active);
            secondary.Balance = 0m;
            SavingsAccount primary = Account(1, "c1", AccountType.Primary, AccountStatus.Active);
            primary.Balance = 200m;

            harness.Repo
                .Setup(repo => repo.GetTrackedByAccountNumberAsync(
                    secondary.AccountNumber, It.IsAny<CancellationToken>()))
                .ReturnsAsync(secondary);

            harness.Repo
                .Setup(repo => repo.GetTrackedActivePrimaryByClientAsync(
                    "c1", It.IsAny<CancellationToken>()))
                .ReturnsAsync(primary);

            await harness.Sut.CancelAsync(secondary.AccountNumber);

            secondary.Balance.Should().Be(0m);
            primary.Balance.Should().Be(200m);
            secondary.Status.Should().Be(AccountStatus.Cancelled);
            secondary.Transactions.Should().BeEmpty();
            primary.Transactions.Should().BeEmpty();

            harness.UnitOfWork.Verify(unit => unit.SaveChangesAsync(), Times.Once);
        }

        [Fact]
        public async Task CancelAsync_WithoutAuthenticatedAdmin_ThrowsInvalidOperationException()
        {
            var harness = new Harness();
            harness.CurrentUser.SetupGet(current => current.UserId).Returns((string?)null);

            Func<Task> act = () => harness.Sut.CancelAsync("100000002");

            await act.Should()
                .ThrowAsync<InvalidOperationException>()
                .WithMessage("No se pudo identificar al administrador autenticado.");

            harness.UnitOfWork.Verify(
                unit => unit.ExecuteInTransactionAsync(It.IsAny<Func<Task>>()), Times.Never);
        }
    }
}