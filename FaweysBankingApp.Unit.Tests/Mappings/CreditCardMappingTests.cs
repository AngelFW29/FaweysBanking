using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels;
using FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos;
using FaweysBankingApp.Core.Application.ViewModels.CreditCard;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace FaweysBankingApp.Unit.Tests.Mappings
{
    public sealed class CreditCardMappingTests
    {
        private readonly IMapper _mapper = new MapperConfiguration(
                configuration =>
                {
                    configuration.AddProfile<CreditCardViewModelProfile>();
                    configuration.AddProfile<SavingsAccountViewModelProfile>();
                    configuration.AddProfile<CreditCardEntityProfile>();
                },
                NullLoggerFactory.Instance)
            .CreateMapper();

        [Fact]
        public void Configuration_IsValid()
            => _mapper.ConfigurationProvider.AssertConfigurationIsValid();

        [Fact]
        public void CardDetailDto_MapsCardAndPagedConsumptions()
        {
            CardDetailDto dto = new()
            {
                Card = new CreditCardDto
                {
                    Id = 7,
                    MaskedCardNumber = "************3456",
                    ClientFullName = "Ana Uno",
                    CreditLimit = 5000m,
                    AvailableCredit = 4500m,
                    CurrentDebt = 500m,
                    ExpirationDate = "03/29",
                    Status = CardStatus.Active
                },
                Consumptions = new PagedResult<CardConsumptionDto>
                {
                    Page = 1,
                    PageSize = 20,
                    TotalRecords = 1,
                    Data =
                    [
                        new CardConsumptionDto
                        {
                            Id = 3,
                            Amount = 500m,
                            CommerceName = "Tienda Uno",
                            Status = ConsumptionStatus.Approved
                        }
                    ]
                }
            };

            CardDetailViewModel model = _mapper.Map<CardDetailViewModel>(dto);

            model.Id.Should().Be(7);
            model.MaskedCardNumber.Should().Be("************3456");
            model.ClientFullName.Should().Be("Ana Uno");
            model.CurrentDebt.Should().Be(500m);
            model.Consumptions.Should().ContainSingle();
            model.Consumptions[0].CommerceName.Should().Be("Tienda Uno");
            model.TotalRecords.Should().Be(1);
            model.TotalPages.Should().Be(1);
        }

        [Fact]
        public void CardFilterViewModel_MapsFiltersAndKeepsDefaultPageSize()
        {
            CardFilterViewModel filter = new()
            {
                IdCard = "001",
                StatusFilter = CardStatusFilter.All,
                Page = 2
            };

            CardFilterDto dto = _mapper.Map<CardFilterDto>(filter);

            dto.IdCard.Should().Be("001");
            dto.StatusFilter.Should().Be(CardStatusFilter.All);
            dto.Page.Should().Be(2);
            dto.PageSize.Should().Be(20);
        }
    }
}
