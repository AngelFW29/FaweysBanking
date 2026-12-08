using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Dashboard;
using FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels;
using FaweysBankingApp.Core.Application.ViewModels.Dashboard;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace FaweysBankingApp.Unit.Tests.Mappings
{
    public sealed class AdminDashboardMappingTests
    {
        private static IMapper CreateMapper()
            => new MapperConfiguration(
                    configuration => configuration.AddProfile<AdminDashboardProfile>(),
                    NullLoggerFactory.Instance)
                .CreateMapper();

        [Fact]
        public void AdminDashboardDto_To_ViewModel_MapsAllIndicators()
        {
            AdminDashboardDto dto = new()
            {
                TotalHistoricalTransactions = 10,
                TodayTransactions = 2,
                TotalHistoricalPayments = 4,
                TodayPayments = 1,
                ActiveClients = 3,
                InactiveClients = 1,
                TotalFinancialProducts = 6,
                ActiveLoans = 2,
                ActiveCreditCards = 2,
                ActiveSavingsAccounts = 2,
                AverageDebtPerClient = 1234.56m
            };

            AdminDashboardViewModel viewModel =
                CreateMapper().Map<AdminDashboardViewModel>(dto);

            viewModel.Should().BeEquivalentTo(dto);
        }
    }
}
