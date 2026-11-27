using FaweysBankingApp.Core.Application.Dtos.Beneficiary;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IBeneficiaryService : IGenericService<SaveBeneficiaryDto, BeneficiaryDto>
    {
        Task<IReadOnlyList<BeneficiaryDto>> GetCurrentClientBeneficiariesAsync(
            CancellationToken cancellationToken = default);
    }
}
