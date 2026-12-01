using FaweysBankingApp.Core.Application.Dtos.Client;

namespace FaweysBankingApp.Core.Application.Interfaces;

public interface IClientService
{
    Task<ClientHomeDto> GetHomeAsync(string clientId);

    
    Task<List<ClientBeneficiaryDto>> GetBeneficiariesAsync(string clientId);
    Task AddBeneficiaryAsync(string clientId, string accountNumber);
    Task RemoveBeneficiaryAsync(string clientId, int beneficiaryId);
}