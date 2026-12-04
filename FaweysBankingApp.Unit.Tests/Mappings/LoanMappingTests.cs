using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels;
using FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos;
using FaweysBankingApp.Core.Application.ViewModels.Loan;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace FaweysBankingApp.Unit.Tests.Mappings
{
    public sealed class LoanMappingTests
    {
        private static IMapper CreateMapper()
            => new MapperConfiguration(
                    configuration =>
                    {
                        configuration.AddProfile<LoanEntityProfile>();
                        configuration.AddProfile<LoanViewModelProfile>();
                        configuration.AddProfile<SavingsAccountViewModelProfile>();
                    },
                    NullLoggerFactory.Instance)
                .CreateMapper();

        [Fact]
        public void Loan_To_LoanDto_MapsBaseProperties()
        {
            Loan loan = new()
            {
                Id = 7,
                LoanNumber = "123456789",
                ClientId = "c1",
                CapitalAmount = 50000m,
                TermInMonths = 24,
                AnnualInterestRate = 14.5m,
                Status = LoanStatus.Active,
                CreatedByUserId = "admin-1",
                CreatedAt = new DateTime(2026, 1, 10)
            };

            LoanDto dto = CreateMapper().Map<LoanDto>(loan);

            dto.Id.Should().Be(7);
            dto.LoanNumber.Should().Be("123456789");
            dto.CapitalAmount.Should().Be(50000m);
            dto.TermInMonths.Should().Be(24);
            dto.AnnualInterestRate.Should().Be(14.5m);
            dto.Status.Should().Be(LoanStatus.Active);
        }

        [Fact]
        public void LoanDetailDto_To_ViewModel_MapsInstallmentsAndClientStatus()
        {
            LoanDetailDto dto = new()
            {
                Loan = new LoanDto
                {
                    Id = 9,
                    LoanNumber = "987654321",
                    ClientFullName = "Ana Uno",
                    CapitalAmount = 12000m,
                    TermInMonths = 12,
                    AnnualInterestRate = 0m,
                    Status = LoanStatus.Active,
                    ClientIsLate = true,
                    PendingAmount = 3000m
                },
                Installments =
                [
                    new LoanInstallmentDto
                    {
                        InstallmentNumber = 1,
                        DueDate = new DateTime(2026, 2, 1),
                        InstallmentAmount = 1000m,
                        PendingAmount = 1000m,
                        PaymentStatus = InstallmentPaymentStatus.Pending,
                        IsLate = true
                    }
                ]
            };

            LoanDetailViewModel model = CreateMapper().Map<LoanDetailViewModel>(dto);

            model.LoanNumber.Should().Be("987654321");
            model.ClientFullName.Should().Be("Ana Uno");
            model.StatusText.Should().Be("Activo");
            model.ClientStatusText.Should().Be("En mora");
            model.Installments.Should().ContainSingle();
            model.Installments[0].PaymentStatusText.Should().Be("Pendiente");
            model.Installments[0].LateText.Should().Be("Sí");
        }

        [Fact]
        public void AssignLoanViewModel_To_SaveLoanDto_MapsValues()
        {
            AssignLoanViewModel model = new()
            {
                ClientId = "c1",
                TermInMonths = 24,
                Amount = 50000m,
                AnnualInterestRate = 12m
            };

            SaveLoanDto dto = CreateMapper().Map<SaveLoanDto>(model);

            dto.ClientId.Should().Be("c1");
            dto.TermInMonths.Should().Be(24);
            dto.Amount.Should().Be(50000m);
            dto.AnnualInterestRate.Should().Be(12m);
        }
    }
}
