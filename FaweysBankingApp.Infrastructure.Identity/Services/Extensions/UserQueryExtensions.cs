using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using FaweysBankingApp.Infrastructure.Identity.Entities;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Identity.Services.Extensions
{
    internal record UserWithRole
    {
        public AppUser User { get; set; } = null!;
        public string RoleName { get; set; } = null!;
    }
    internal static class UserQueryExtensions
    {
        public static IQueryable<UserWithRole> UsersWithRoles(this IdentityContext context) =>
            from user in context.Users
            join userRole in context.UserRoles on user.Id equals userRole.UserId
            join role in context.Roles on userRole.RoleId equals role.Id
            select new UserWithRole { User = user, RoleName = role.Name! };
        public static async Task<PagedResult<UserDto>> ToPagedDtoAsync(this IQueryable<UserWithRole> query, int page, int pageSize, CancellationToken cancellationToken)
        {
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