namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface ICvcService
    {
        string GenerateCvc();
        string Hash(string cvc);
        bool Verify(string? cvc, string? storedHash);
    }
}
