using FaweysBankingApp.Core.Application.Common;
using FluentAssertions;

namespace FaweysBankingApp.Unit.Tests.Common
{
    public sealed class CardNumberMaskerTests
    {
        [Fact]
        public void Mask_SixteenDigits_ReturnsTwelveAsterisksAndLastFour()
        {
            CardNumberMasker.Mask("1234567890123456")
                .Should()
                .Be("************3456");
        }

        [Fact]
        public void LastFour_SixteenDigits_ReturnsLastFour()
        {
            CardNumberMasker.LastFour("1234567890123456").Should().Be("3456");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Mask_NullOrEmpty_DoesNotThrow(string? cardNumber)
        {
            Action act = () => CardNumberMasker.Mask(cardNumber);

            act.Should().NotThrow();
            CardNumberMasker.Mask(cardNumber).Should().Be("****************");
        }

        [Fact]
        public void LastFour_ShortInput_DoesNotThrow()
        {
            CardNumberMasker.LastFour("12").Should().Be("0012");
            CardNumberMasker.LastFour("1").Should().Be("0001");
        }

        [Fact]
        public void Mask_Null_StillHasSixteenCharacters()
        {
            CardNumberMasker.Mask(null).Should().HaveLength(16);
        }
    }
}
