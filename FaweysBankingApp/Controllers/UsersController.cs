using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.User;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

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
        public IActionResult Create() => View(new CreateUserViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var result = await _userService.CreateAsync(_mapper.Map<CreateUserDto>(vm), CurrentUserId);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error);
                }

                return View(vm);
            }

            TempData["SuccessMessage"] = "Usuario creado correctamente.";
            if (result.Warning is not null)
            {
                TempData["WarningMessage"] = result.Warning;
            }

            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> Edit(string id)
        {
            try
            {
                var user = await _userService.GetForEditAsync(id, CurrentUserId);
                return View(_mapper.Map<EditUserViewModel>(user));
            }
            catch (BusinessException ex)
            {
                return RedirectWithError(ex.Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel vm)
        {
            if (!ModelState.IsValid) return View(vm);

            try
            {
                var result = await _userService.UpdateAsync(_mapper.Map<EditUserDto>(vm), CurrentUserId);
                if (!result.Succeeded)
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }

                    return View(vm);
                }
            }
            catch (BusinessException ex)
            {
                return RedirectWithError(ex.Message);
            }

            TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }
        public async Task<IActionResult> ChangeStatus(string id)
        {
            try
            {
                var user = await _userService.GetForStatusChangeAsync(id, CurrentUserId);
                return View(_mapper.Map<UserViewModel>(user));
            }
            catch (BusinessException ex)
            {
                return RedirectWithError(ex.Message);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(string id, bool activate)
        {
            try
            {
                await _userService.SetStatusAsync(id, activate, CurrentUserId);
            }
            catch (BusinessException ex)
            {
                return RedirectWithError(ex.Message);
            }

            TempData["SuccessMessage"] = "El estado del usuario fue actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        #region Methods private
        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
        private static Roles? ParseWebRole(string? role) =>
                Enum.TryParse<Roles>(role, out var parsed) && Enum.IsDefined(parsed) && parsed != Roles.Comercio
                    ? parsed
                    : null;
        private IActionResult RedirectWithError(string message)
        {
            TempData["ErrorMessage"] = message;
            return RedirectToAction(nameof(Index));
        }
        #endregion
    }
}