namespace FaweysBankingApp.Core.Application.Common
{
    public static class CardNumberMasker
    {
        public const int VisibleDigits = 4;
        private const int MaskLength = 12;

        public static string Mask(string? cardNumber)
            => new string('*', MaskLength) + LastFour(cardNumber);

        public static string LastFour(string? cardNumber)
        {
            string normalized = cardNumber?.Trim() ?? string.Empty;

            if (normalized.Length == 0)
            {
                return "****";
            }

            return normalized.Length <= VisibleDigits
                ? normalized.PadLeft(VisibleDigits, '0')
                : normalized[^VisibleDigits..];
        }
    }
}
