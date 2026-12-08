using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Features.HermesPay.Commands;
using FluentAssertions;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Features.HermesPay;

public sealed class ProcessPaymentCommandValidatorTests
{
    private readonly ProcessPaymentCommandValidator _sut = new();

    private static HermesPaymentRequest ValidRequest() => new()
    {
        CardNumber = "1234567890123456",
        MonthExpirationCard = "12",
        YearExpirationCard = "28",
        Cvc = "123",
        TransactionAmount = 50m
    };

    [Fact]
    public void Validate_ValidRequest_Passes()
    {
        var result = _sut.Validate(new ProcessPaymentCommand(1, ValidRequest()));
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidCommerceId_Fails(int commerceId)
    {
        var result = _sut.Validate(new ProcessPaymentCommand(commerceId, ValidRequest()));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_EmptyCardNumber_Fails()
    {
        var r = ValidRequest(); r.CardNumber = "";
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("12345678901234")]   // 14 dígitos
    [InlineData("12345678901234567890")] // 20 dígitos
    public void Validate_WrongCardNumberLength_Fails(string number)
    {
        var r = ValidRequest(); r.CardNumber = number;
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_CardNumberWithLetters_Fails()
    {
        var r = ValidRequest(); r.CardNumber = "12345678ABCD3456";
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("1")]
    [InlineData("12")]
    [InlineData("1234")]
    public void Validate_InvalidCvcLength_Fails(string cvc)
    {
        var r = ValidRequest(); r.Cvc = cvc;
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_CvcWithLetters_Fails()
    {
        var r = ValidRequest(); r.Cvc = "1a3";
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public void Validate_NonPositiveAmount_Fails(decimal amount)
    {
        var r = ValidRequest(); r.TransactionAmount = amount;
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }

    [Fact]
    public void Validate_EmptyExpiration_Fails()
    {
        var r = ValidRequest(); r.MonthExpirationCard = ""; r.YearExpirationCard = "";
        _sut.Validate(new ProcessPaymentCommand(1, r)).IsValid.Should().BeFalse();
    }
}