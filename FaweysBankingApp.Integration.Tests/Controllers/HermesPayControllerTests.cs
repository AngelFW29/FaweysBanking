using System.Linq.Expressions;
using System.Security.Claims;
using FaweysBankingApi.Controllers;
using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Features.HermesPay.Commands;
using FaweysBankingApp.Core.Application.Features.HermesPay.Queries;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Controllers;

public sealed class HermesPayControllerTests
{
    private static readonly Commerce TestCommerce = new()
    {
        Id = 1,
        Name = "Tienda Demo",
        Email = "t@x.com",
        PhoneNumber = "809",
        Rnc = "101",
        CreatedByUserId = "admin",
        UserId = "user-commerce",
        IsActive = true
    };

    private static HermesPayController BuildController(
        string userId, string role, out Mock<IMediator> mediator)
    {
        mediator = new Mock<IMediator>();
        mediator
            .Setup(m => m.Send(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HermesTransactionsDto { CommerceId = 1, TotalRecords = 0 });

        var commerces = new Mock<IGenericRepository<Commerce>>();
        commerces
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<Commerce, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync(new[] { TestCommerce });

        var controller = new HermesPayController(mediator.Object, commerces.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, userId),
                        new Claim(ClaimTypes.Role, role)
                    }, "TestAuth"))
                }
            }
        };
        return controller;
    }

    [Fact]
    public async Task GetTransactions_Comercio_IgnoresUrlCommerceId_UsesJwtCommerceId()
    {
        var controller = BuildController("user-commerce", "Comercio", out var mediator);

        // URL dice 999, pero debe usar 1 (del JWT)
        var result = await controller.GetTransactions(999, 1, 20, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        mediator.Verify(m => m.Send(
            It.Is<GetTransactionsQuery>(q => q.CommerceId == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTransactions_Administrador_UsesUrlCommerceId()
    {
        var controller = BuildController("user-admin", "Administrador", out var mediator);

        var result = await controller.GetTransactions(999, 1, 20, CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();
        mediator.Verify(m => m.Send(
            It.Is<GetTransactionsQuery>(q => q.CommerceId == 999),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetTransactions_Comercio_WithoutOwnedCommerce_ReturnsForbid()
    {
        var mediator = new Mock<IMediator>();
        var commerces = new Mock<IGenericRepository<Commerce>>();
        commerces
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<Commerce, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync(Array.Empty<Commerce>());

        var controller = new HermesPayController(mediator.Object, commerces.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "user-sin-comercio"),
                        new Claim(ClaimTypes.Role, "Comercio")
                    }, "TestAuth"))
                }
            }
        };

        var result = await controller.GetTransactions(1, 1, 20, CancellationToken.None);

        result.Should().BeOfType<ForbidResult>();
        mediator.Verify(m => m.Send(It.IsAny<GetTransactionsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessPayment_Comercio_IgnoresUrlCommerceId_UsesJwtCommerceId()
    {
        var mediator = new Mock<IMediator>();
        var commerces = new Mock<IGenericRepository<Commerce>>();
        commerces
            .Setup(r => r.FindAsync(
                It.IsAny<Expression<Func<Commerce, bool>>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<Expression<Func<Commerce, object>>[]>()))
            .ReturnsAsync(new[] { TestCommerce });

        var controller = new HermesPayController(mediator.Object, commerces.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "user-commerce"),
                        new Claim(ClaimTypes.Role, "Comercio")
                    }, "TestAuth"))
                }
            }
        };

        var request = new HermesPaymentRequest
        {
            CardNumber = "1111222233334444",
            MonthExpirationCard = "12",
            YearExpirationCard = "28",
            Cvc = "123",
            TransactionAmount = 50m
        };

        var result = await controller.ProcessPayment(999, request, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();
        mediator.Verify(m => m.Send(
            It.Is<ProcessPaymentCommand>(c => c.CommerceId == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}