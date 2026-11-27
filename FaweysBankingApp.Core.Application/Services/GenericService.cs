using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FaweysBankingApp.Core.Application.Services
{
    public class GenericService<TSaveDto, TDto, TEntity> : IGenericService<TSaveDto, TDto>
    where TSaveDto : class
    where TDto : class
    where TEntity : BasicEntity<int>
    {
        protected readonly IGenericRepository<TEntity> Repository;
        protected readonly IUnitOfWork UnitOfWork;
        protected readonly IMapper Mapper;
        protected readonly ILogger<GenericService<TSaveDto, TDto, TEntity>> Logger;

        public GenericService(
            IGenericRepository<TEntity> repository,
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ILogger<GenericService<TSaveDto, TDto, TEntity>> logger)
        {
            Repository = repository ?? throw new ArgumentNullException(nameof(repository));
            UnitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            Mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            Logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public virtual async Task<TDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            TEntity? entity = await Repository.GetByIdAsync(id, cancellationToken);
            return entity is null ? null : Mapper.Map<TDto>(entity);
        }

        public virtual async Task<IReadOnlyList<TDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            IReadOnlyList<TEntity> entities = await Repository.GetAllAsync(cancellationToken);
            return Mapper.Map<IReadOnlyList<TDto>>(entities);
        }

        public virtual async Task<TDto> AddAsync(TSaveDto dto, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            TEntity entity = Mapper.Map<TEntity>(dto);
            await BeforeAddAsync(entity, dto, cancellationToken);

            await Repository.AddAsync(entity, cancellationToken);
            await UnitOfWork.SaveChangesAsync();

            Logger.LogInformation(
                "Entidad {EntityName} creada con Id {EntityId}.",
                typeof(TEntity).Name,
                entity.Id);

            return Mapper.Map<TDto>(entity);
        }

        public virtual async Task<TDto> UpdateAsync(int id, TSaveDto dto, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(dto);

            TEntity? existingEntity = await Repository.GetByIdAsync(id, cancellationToken);
            if (existingEntity is null)
            {
                throw new BusinessException($"No se encontró el registro de {typeof(TEntity).Name} con identificador {id}.");
            }

            Mapper.Map(dto, existingEntity);
            await BeforeUpdateAsync(existingEntity, dto, cancellationToken);

            await Repository.UpdateAsync(existingEntity, cancellationToken);
            await UnitOfWork.SaveChangesAsync();

            Logger.LogInformation(
                "Entidad {EntityName} con Id {EntityId} actualizada.",
                typeof(TEntity).Name,
                existingEntity.Id);

            return Mapper.Map<TDto>(existingEntity);
        }

        public virtual async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            TEntity? existingEntity = await Repository.GetByIdAsync(id, cancellationToken);
            if (existingEntity is null)
            {
                throw new BusinessException($"No se encontró el registro de {typeof(TEntity).Name} con identificador {id}.");
            }

            await BeforeDeleteAsync(existingEntity, cancellationToken);

            await Repository.DeleteAsync(existingEntity, cancellationToken);
            await UnitOfWork.SaveChangesAsync();

            Logger.LogInformation(
                "Entidad {EntityName} con Id {EntityId} eliminada.",
                typeof(TEntity).Name,
                existingEntity.Id);
        }
        protected virtual Task BeforeAddAsync(TEntity entity, TSaveDto dto, CancellationToken cancellationToken)
            => Task.CompletedTask;
        protected virtual Task BeforeUpdateAsync(TEntity entity, TSaveDto dto, CancellationToken cancellationToken)
            => Task.CompletedTask;
        protected virtual Task BeforeDeleteAsync(TEntity entity, CancellationToken cancellationToken)
            => Task.CompletedTask;
    }
}
