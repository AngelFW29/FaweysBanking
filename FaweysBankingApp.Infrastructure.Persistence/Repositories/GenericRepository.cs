using FaweysBankingApp.Core.Domain.Common;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace FaweysBankingApp.Infrastructure.Persistence.Repositories
{
    public class GenericRepository<TEntity> : IGenericRepository<TEntity>
     where TEntity : BasicEntity<int>
    {
        protected readonly FaweysBankingAppContext Context;
        protected readonly DbSet<TEntity> DbSet;
        public GenericRepository(FaweysBankingAppContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            DbSet = Context.Set<TEntity>();
        }
        public virtual async Task<TEntity?> GetByIdAsync(
            int id,
            CancellationToken cancellationToken = default,
            params Expression<Func<TEntity, object>>[] includes)
        {
            IQueryable<TEntity> query = ApplyIncludes(DbSet.AsNoTracking(), includes);
            return await query.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
        }
        public virtual async Task<IReadOnlyList<TEntity>> GetAllAsync(
            CancellationToken cancellationToken = default,
            params Expression<Func<TEntity, object>>[] includes)
        {
            IQueryable<TEntity> query = ApplyIncludes(DbSet.AsNoTracking(), includes);
            return await query.ToListAsync(cancellationToken);
        }
        public virtual async Task<IReadOnlyList<TEntity>> FindAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken = default,
            params Expression<Func<TEntity, object>>[] includes)
        {
            ArgumentNullException.ThrowIfNull(predicate);

            IQueryable<TEntity> query = ApplyIncludes(DbSet.AsNoTracking(), includes);
            return await query.Where(predicate).ToListAsync(cancellationToken);
        }
        public virtual async Task<bool> ExistsAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            return await DbSet.AsNoTracking().AnyAsync(predicate, cancellationToken);
        }
        public virtual async Task<int> CountAsync(
            Expression<Func<TEntity, bool>>? predicate = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<TEntity> query = DbSet.AsNoTracking();
            if (predicate is not null)
            {
                query = query.Where(predicate);
            }

            return await query.CountAsync(cancellationToken);
        }
        public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            await DbSet.AddAsync(entity, cancellationToken);
        }
        public virtual async Task AddRangeAsync(IEnumerable<TEntity> entities, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entities);
            await DbSet.AddRangeAsync(entities, cancellationToken);
        }
        public virtual Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            DbSet.Update(entity);
            return Task.CompletedTask;
        }
        public virtual Task DeleteAsync(TEntity entity, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(entity);
            DbSet.Remove(entity);
            return Task.CompletedTask;
        }
        protected static IQueryable<TEntity> ApplyIncludes(
            IQueryable<TEntity> query,
            params Expression<Func<TEntity, object>>[] includes)
        {
            if (includes is null || includes.Length == 0)
            {
                return query;
            }

            foreach (Expression<Func<TEntity, object>> include in includes)
            {
                if (include is not null)
                {
                    query = query.Include(include);
                }
            }

            return query;
        }
    }
}
