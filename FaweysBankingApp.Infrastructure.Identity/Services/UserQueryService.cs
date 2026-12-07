using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public sealed class UserQueryService : IUserQueryService
    {
        private static readonly Expression<Func<AppUser, ClientSummaryDto>> ToSummary =
            user => new ClientSummaryDto
            {
                ClientId = user.Id,
                IdCard = user.IdCard ?? string.Empty,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email ?? string.Empty,
                IsActive = user.IsActive
            };

        private readonly IdentityContext _context;

        public UserQueryService(IdentityContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }
        public async Task<ClientSummaryDto?> GetClientByIdCardAsync(
            string idCard,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(idCard))
            {
                return null;
            }

            string normalizedIdCard = idCard.Trim();

            return await ClientsQuery()
                .Where(user => user.IdCard == normalizedIdCard)
                .Select(ToSummary)
                .FirstOrDefaultAsync(cancellationToken);
        }
        public async Task<ClientSummaryDto?> GetClientByIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                return null;
            }

            string normalizedClientId = clientId.Trim();

            return await ClientsQuery()
                .Where(user => user.Id == normalizedClientId)
                .Select(ToSummary)
                .FirstOrDefaultAsync(cancellationToken);
        }
        public async Task<IReadOnlyList<ClientSummaryDto>> GetActiveClientsAsync(
            string? idCardFilter = null,
            CancellationToken cancellationToken = default)
        {
            IQueryable<AppUser> query = ClientsQuery().Where(user => user.IsActive);

            if (!string.IsNullOrWhiteSpace(idCardFilter))
            {
                string filter = idCardFilter.Trim();

                query = query.Where(user =>
                    user.IdCard != null && user.IdCard.Contains(filter));
            }

            return await query
                .OrderBy(user => user.FirstName)
                .ThenBy(user => user.LastName)
                .ThenBy(user => user.IdCard)
                .Select(ToSummary)
                .ToListAsync(cancellationToken);
        }
        public async Task<IReadOnlyDictionary<string, string>> GetNamesByIdsAsync(
            IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            if (userIds is null)
            {
                return new Dictionary<string, string>();
            }

            List<string> ids = userIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            var rows = await _context.Users
                .AsNoTracking()
                .Where(user => ids.Contains(user.Id))
                .Select(user => new { user.Id, user.FirstName, user.LastName })
                .ToListAsync(cancellationToken);

            return rows.ToDictionary(
                row => row.Id,
                row => $"{row.FirstName} {row.LastName}".Trim(),
                StringComparer.Ordinal);
        }
        public async Task<IReadOnlyList<ClientSummaryDto>> GetClientsByIdsAsync(
            IEnumerable<string> userIds,
            CancellationToken cancellationToken = default)
        {
            if (userIds is null)
            {
                return [];
            }

            List<string> ids = userIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList();

            if (ids.Count == 0)
            {
                return [];
            }

            return await _context.Users
                .AsNoTracking()
                .Where(user => ids.Contains(user.Id))
                .Select(ToSummary)
                .ToListAsync(cancellationToken);
        }

        public async Task<int> CountClientsAsync(
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            return await ClientsQuery()
                .CountAsync(user => user.IsActive == isActive, cancellationToken);
        }
        public async Task<AccountHolderSummaryDto?> GetAccountHolderByIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
                return null;

            string normalizedUserId = userId.Trim();

            return await AccountHoldersQuery()
                .Where(user => user.Id == normalizedUserId)
                .Select(ToAccountHolderSummary)
                .FirstOrDefaultAsync(cancellationToken);
        }

        private IQueryable<AppUser> ClientsQuery()
        {
            string clientRole = Roles.Cliente.ToString().ToUpperInvariant();

            return
                from user in _context.Users.AsNoTracking()
                join userRole in _context.UserRoles on user.Id equals userRole.UserId
                join role in _context.Roles on userRole.RoleId equals role.Id
                where role.NormalizedName == clientRole
                select user;
        }
        private IQueryable<AppUser> AccountHoldersQuery()
        {
            string[] allowedRoles =
            [
                Roles.Cliente.ToString().ToUpperInvariant(),
                Roles.Comercio.ToString().ToUpperInvariant()
            ];

            return
                from user in _context.Users.AsNoTracking()
                join userRole in _context.UserRoles on user.Id equals userRole.UserId
                join role in _context.Roles on userRole.RoleId equals role.Id
                where allowedRoles.Contains(role.NormalizedName!)
                select user;
        }
        private static readonly Expression<Func<AppUser, AccountHolderSummaryDto>> ToAccountHolderSummary =
            user => new AccountHolderSummaryDto
            {
                ClientId = user.Id,
                FullName = user.FirstName + " " + user.LastName
            };
    }
}