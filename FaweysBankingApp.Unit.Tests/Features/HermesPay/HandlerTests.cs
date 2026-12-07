using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Features.HermesPay.Commands;
using FaweysBankingApp.Core.Application.Features.HermesPay.Queries;
using FaweysBankingApp.Core.Application.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Features.HermesPay;

public sealed class ProcessPaymentCommandHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToPaymentService()
    {
        var service = new Mock<IPaymentService>();
        var handler = new ProcessPaymentCommandHandler(service.Object);
        var req = new HermesPaymentRequest
        {
            CardNumber = "1234567890123456",
            MonthExpirationCard = "12",
            YearExpirationCard = "28",
            Cvc = "123",
            TransactionAmount = 50m
        };

        await handler.Handle(new ProcessPaymentCommand(1, req), CancellationToken.None);

        service.Verify(s => s.ProcessPaymentAsync(1, req), Times.Once);
    }
}

public sealed class GetTransactionsQueryHandlerTests
{
    [Fact]
    public async Task Handle_DelegatesToPaymentService()
    {
        var expected = new HermesTransactionsDto { CommerceId = 1, TotalRecords = 0 };
        var service = new Mock<IPaymentService>();
        service.Setup(s => s.GetTransactionsAsync(1, 1, 20)).ReturnsAsync(expected);
        var handler = new GetTransactionsQueryHandler(service.Object);

        var result = await handler.Handle(new GetTransactionsQuery(1, 1, 20), CancellationToken.None);

        result.Should().BeSameAs(expected);
        service.Verify(s => s.GetTransactionsAsync(1, 1, 20), Times.Once);
    }
}