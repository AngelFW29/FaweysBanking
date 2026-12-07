using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Application.Features.Commerces.Commands;
using FaweysBankingApp.Core.Application.Features.Commerces.Queries;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentAssertions;
using Moq;

namespace FaweysBankingApp.Unit.Tests.Features.Commerces
{
    public class CommerceHandlersTests
    {
        private readonly Mock<ICommerceService> _commerceService = new();
        private readonly Mock<ICurrentUserService> _currentUser = new();
        public CommerceHandlersTests()
        {
            _currentUser.Setup(c => c.UserId).Returns("admin-id");
        }

        [Fact]
        public async Task GetCommerces_SendsPagingAndStatusToService()
        {
            var expected = new PagedResult<CommerceDto>();
            _commerceService
                .Setup(s => s.GetPagedAsync(2, 10, "inactivo", It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);
            var handler = new GetCommercesQueryHandler(_commerceService.Object);

            var result = await handler.Handle(
                new GetCommercesQuery { Page = 2, PageSize = 10, Status = "inactivo" }, CancellationToken.None);

            result.Should().BeSameAs(expected);
        }

        [Fact]
        public async Task GetCommerceById_ReturnsDetailFromService()
        {
            var expected = new CommerceDetailDto { Id = 5 };
            _commerceService
                .Setup(s => s.GetDetailAsync(5, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expected);
            var handler = new GetCommerceByIdQueryHandler(_commerceService.Object);

            var result = await handler.Handle(new GetCommerceByIdQuery(5), CancellationToken.None);

            result.Should().BeSameAs(expected);
        }

        [Fact]
        public async Task CreateCommerce_SendsDataAndResponsibleUser()
        {
            _commerceService
                .Setup(s => s.CreateAsync(
                    It.Is<SaveCommerceDto>(d =>
                        d.Name == "Tienda Demo" && d.Description == "Desc" &&
                        d.Email == "contacto@tiendademo.com" && d.PhoneNumber == "8095551234" &&
                        d.Rnc == "101999999"),
                    "admin-id",
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CommerceDto { Id = 7 });
            var handler = new CreateCommerceCommandHandler(_commerceService.Object, _currentUser.Object);

            var result = await handler.Handle(
                new CreateCommerceCommand
                {
                    Name = "Tienda Demo",
                    Description = "Desc",
                    Email = "contacto@tiendademo.com",
                    PhoneNumber = "8095551234",
                    Rnc = "101999999"
                },
                CancellationToken.None);

            result.Id.Should().Be(7);
        }

        [Fact]
        public async Task UpdateCommerce_SendsRouteIdAndData()
        {
            _commerceService
                .Setup(s => s.UpdateAsync(
                    5, It.Is<SaveCommerceDto>(d => d.Rnc == "101999999" && d.Name == "Tienda Nueva"),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var handler = new UpdateCommerceCommandHandler(_commerceService.Object);

            await handler.Handle(
                new UpdateCommerceCommand
                {
                    Id = 5,
                    Name = "Tienda Nueva",
                    Email = "nueva@tienda.com",
                    PhoneNumber = "8095550000",
                    Rnc = "101999999"
                },
                CancellationToken.None);

            _commerceService.Verify(
                s => s.UpdateAsync(5, It.IsAny<SaveCommerceDto>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task ChangeCommerceStatus_SendsIdStatusAndCurrentUser(bool status)
        {
            _commerceService
                .Setup(s => s.ChangeStatusAsync(5, status, "admin-id", It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var handler = new ChangeCommerceStatusCommandHandler(_commerceService.Object, _currentUser.Object);

            await handler.Handle(new ChangeCommerceStatusCommand { Id = 5, Status = status }, CancellationToken.None);

            _commerceService.Verify(
                s => s.ChangeStatusAsync(5, status, "admin-id", It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}