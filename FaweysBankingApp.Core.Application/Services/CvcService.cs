using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using FaweysBankingApp.Core.Application.Interfaces;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class CvcService : ICvcService
    {
        private const int CvcLength = 3;
        private const int CvcRange = 1000;

        public string GenerateCvc()
            => RandomNumberGenerator
                .GetInt32(CvcRange)
                .ToString("D3", CultureInfo.InvariantCulture);

        public string Hash(string cvc)
        {
            if (!IsValidCvc(cvc))
            {
                throw new ArgumentException(
                    "El CVC debe tener exactamente 3 dígitos.",
                    nameof(cvc));
            }

            byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes(cvc));

            return Convert.ToHexString(digest).ToLowerInvariant();
        }

        public bool Verify(string? cvc, string? storedHash)
        {
            if (!IsValidCvc(cvc) || string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            string computed = Hash(cvc!);

            return CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(computed),
                Encoding.ASCII.GetBytes(storedHash.Trim().ToLowerInvariant()));
        }

        private static bool IsValidCvc(string? cvc)
            => cvc is { Length: CvcLength } &&
               cvc.All(character => character is >= '0' and <= '9');
    }
}
