using FaweysBankingApp.Core.Application.Services;
using FluentAssertions;

namespace FaweysBankingApp.Unit.Tests.Services
{
    public sealed class CvcServiceTests
    {
        private const string KnownHashOf123 =
            "a665a45920422f9d417e4867efdc4fb8a04a1f3fff1fa07e998e86f7f7a27ae3";

        private readonly CvcService _sut = new();

        [Fact]
        public void GenerateCvc_AlwaysHasExactlyThreeDigits()
        {
            for (int i = 0; i < 5000; i++)
            {
                string cvc = _sut.GenerateCvc();

                cvc.Should().HaveLength(3);
                cvc.Should().MatchRegex("^[0-9]{3}$");
            }
        }

        [Fact]
        public void GenerateCvc_AllowsLeadingZeros()
        {
            bool sawLeadingZero = false;

            for (int i = 0; i < 2000 && !sawLeadingZero; i++)
            {
                sawLeadingZero = _sut.GenerateCvc()[0] == '0';
            }

            sawLeadingZero.Should().BeTrue();
        }

        [Fact]
        public void Hash_Of123_MatchesKnownSha256Vector()
        {
            _sut.Hash("123").Should().Be(KnownHashOf123);
        }

        [Fact]
        public void Hash_IsLowercaseHexadecimalOf64Characters()
        {
            string hash = _sut.Hash("007");

            hash.Should().HaveLength(64);
            hash.Should().MatchRegex("^[0-9a-f]{64}$");
        }

        [Fact]
        public void Verify_CorrectCvc_ReturnsTrue()
        {
            _sut.Verify("123", KnownHashOf123).Should().BeTrue();
        }

        [Fact]
        public void Verify_AcceptsUppercaseStoredHash()
        {
            _sut.Verify("123", KnownHashOf123.ToUpperInvariant()).Should().BeTrue();
        }

        [Fact]
        public void Verify_DifferentCvc_ReturnsFalse()
        {
            _sut.Verify("124", KnownHashOf123).Should().BeFalse();
        }

        [Theory]
        [InlineData("12")]
        [InlineData("1234")]
        [InlineData("1a3")]
        [InlineData(" 12")]
        [InlineData("")]
        [InlineData(null)]
        public void Verify_InvalidCvcFormat_ReturnsFalse(string? cvc)
        {
            _sut.Verify(cvc, KnownHashOf123).Should().BeFalse();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Verify_EmptyStoredHash_ReturnsFalse(string? storedHash)
        {
            _sut.Verify("123", storedHash).Should().BeFalse();
        }

        [Fact]
        public void Hash_InvalidCvc_ThrowsArgumentException()
        {
            Action act = () => _sut.Hash("12");

            act.Should().Throw<ArgumentException>();
        }
    }
}
