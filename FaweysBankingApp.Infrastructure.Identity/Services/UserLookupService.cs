using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Infrastructure.Identity.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FaweysBankingApp.Infrastructure.Identity.Services;

public class UserLookupService : IUserLookupService
{
    private readonly IdentityContext _context;
    public UserLookupService(IdentityContext context) => _context = context;

    public async Task<string?> GetEmailAsync(string userId)
        => (await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId))?.Email;

    public async Task<string?> GetFullNameAsync(string userId)
    {
        var u = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        return u is null ? null : $"{u.FirstName} {u.LastName}";
    }
}