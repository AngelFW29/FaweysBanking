using FaweysBankingApp.Core.Application.Features.HermesPay.Queries;
using FluentAssertions;
using Xunit;

namespace FaweysBankingApp.Unit.Tests.Features.HermesPay;

public sealed class GetTransactionsQueryValidatorTests
{
    private readonly GetTransactionsQueryValidator _sut = new();

    [Fact]
    public void Validate_ValidQuery_Passes() =>
        _sut.Validate(new GetTransactionsQuery(1, 1, 20)).IsValid.Should().BeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Validate_InvalidCommerceId_Fails(int commerceId) =>
        _sut.Validate(new GetTransactionsQuery(commerceId, 1, 20)).IsValid.Should().BeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_InvalidPage_Fails(int page) =>
        _sut.Validate(new GetTransactionsQuery(1, page, 20)).IsValid.Should().BeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    [InlineData(100)]
    public void Validate_InvalidPageSize_Fails(int pageSize) =>
        _sut.Validate(new GetTransactionsQuery(1, 1, pageSize)).IsValid.Should().BeFalse();

    [Fact]
    public void Validate_Size20_Passes() =>
        _sut.Validate(new GetTransactionsQuery(1, 1, 20)).IsValid.Should().BeTrue();

    [Fact]
    public void Validate_Size1_Passes() =>
        _sut.Validate(new GetTransactionsQuery(1, 1, 1)).IsValid.Should().BeTrue();
}