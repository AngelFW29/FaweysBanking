using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.User;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Administrador))]
    public class UsersController : Controller
    {
        private readonly IUserService _userService;
        private readonly IMapper _mapper;
        public UsersController(IUserService userService, IMapper mapper)
        {
            _userService = userService;
            _mapper = mapper;
        }
        public async Task<IActionResult> Index(string? role, int page = 1)
        {
            var selectedRole = ParseWebRole(role);

            var result = await _userService.GetPagedAsync(new UserFilterDto { Role = selectedRole, Page = page });

            return View(new UserListViewModel
            {
                Users = _mapper.Map<PagedResult<UserViewModel>>(result),
                SelectedRole = selectedRole?.ToString()
            });
        }

        #region Methods private
        private static Roles? ParseWebRole(string? role) =>
                Enum.TryParse<Roles>(role, out var parsed) && Enum.IsDefined(parsed) && parsed != Roles.Comercio
                    ? parsed
                    : null;
        #endregion
    }
}