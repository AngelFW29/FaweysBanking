using FaweysBankingApp.Core.Application.Interfaces;

namespace FaweysBankingApp.Core.Application.Services
{
    public sealed class DateTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => DateTime.UtcNow;
    }
}
