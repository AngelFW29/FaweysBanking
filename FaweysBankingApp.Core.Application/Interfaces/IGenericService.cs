using FaweysBankingApp.Core.Application.Common;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IGenericService<TSaveDto, TDto>
    where TSaveDto : class
    where TDto : class
    {
        Task<TDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TDto>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<TDto> AddAsync(TSaveDto dto, CancellationToken cancellationToken = default);
        Task<TDto> UpdateAsync(int id, TSaveDto dto, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}