namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IProductNumberGenerator
    {
        Task<string> GenerateSavingsAccountNumberAsync(CancellationToken cancellationToken = default);
        Task<string> GenerateLoanNumberAsync(CancellationToken cancellationToken = default);
        Task<string> GenerateCreditCardNumberAsync(CancellationToken cancellationToken = default);
    }
}
