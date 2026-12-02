using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Identity.Services
{
    public class UserService : IUserService
    {
        private readonly IdentityContext _context;

        public UserService(IdentityContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<UserDto>> GetPagedAsync(UserFilterDto filter, CancellationToken cancellationToken = default)
        {
            var page = Math.Max(filter.Page, PaginationDefaults.DefaultPage);
            var pageSize = Math.Clamp(filter.PageSize, 1, PaginationDefaults.MaxPageSize);
            var commerceRole = Roles.Comercio.ToString();

            var query = from user in _context.Users
                        join userRole in _context.UserRoles on user.Id equals userRole.UserId
                        join role in _context.Roles on userRole.RoleId equals role.Id
                        where role.Name != commerceRole
                        select new { User = user, RoleName = role.Name };

            if (filter.Role.HasValue)
            {
                var roleName = filter.Role.Value.ToString();
                query = query.Where(x => x.RoleName == roleName);
            }

            var totalRecords = await query.CountAsync(cancellationToken);

            var data = await query
                .OrderByDescending(x => x.User.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new UserDto
                {
                    Id = u.User.Id,
                    UserName = u.User.UserName!,
                    IdCard = u.User.IdCard!, //Ojo
                    FirstName = u.User.FirstName,
                    LastName = u.User.LastName,
                    Email = u.User.Email!,
                    Role = u.RoleName!,
                    IsActive = u.User.IsActive
                })
                .ToListAsync(cancellationToken);

            return new PagedResult<UserDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                Data = data
            };

        }
    }
}
