using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.User;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IWebAccountService _accountService;
        private readonly IMapper _mapper;
        public AccountController(IWebAccountService accountService, IMapper mapper)
        {
            _accountService = accountService;
            _mapper = mapper;
        }

        public IActionResult Login(string? returnUrl = null)
        {
            var currentRole = GetCurrentRole();

            if (currentRole is not null)
                return RedirectToRoleHome(currentRole.Value);


            if (!string.IsNullOrEmpty(returnUrl))
            {
                ViewData["WarningMessage"] = UnauthorizedAccessMessage;
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel vm)
        {
            var currentRole = GetCurrentRole();
            if (currentRole is not null)
                return RedirectToRoleHome(currentRole.Value);

            if (!ModelState.IsValid)
                return View(vm);

            var result = await _accountService.LoginAsync(_mapper.Map<LoginDto>(vm));
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage!);
                return View(vm);
            }

            return RedirectToRoleHome(result.Role!.Value);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _accountService.LogoutAsync();
            return RedirectToAction(nameof(Login));
        }
        public IActionResult AccessDenied()
        {
            var role = GetCurrentRole();
            ViewData["HomeUrl"] = role is null ? Url.Action(nameof(Login)) : GetRoleHomeUrl(role.Value);
            return View();
        }
        public async Task<IActionResult> Activate(string? token)
        {
            var result = await _accountService.ActivateAccountAsync(token ?? string.Empty);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        public IActionResult ForgotPassword() => View(new RequestPasswordResetViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(RequestPasswordResetViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var result = await _accountService.RequestPasswordResetAsync(vm.UserName);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(vm);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Login));
        }

        public async Task<IActionResult> ResetPassword(string? token)
        {
            var result = await _accountService.ValidatePasswordResetTokenAsync(token ?? string.Empty);
            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new ResetPasswordViewModel { Token = token! });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel vm)
        {
            if (!ModelState.IsValid)
                return View(vm);

            var result = await _accountService.ResetPasswordAsync(_mapper.Map<ResetPasswordDto>(vm));
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View(vm);
            }

            TempData["SuccessMessage"] = result.Message;
            return RedirectToAction(nameof(Login));
        }
        
        #region Methods private
        private Roles? GetCurrentRole()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            foreach (var role in new[] { Roles.Administrador, Roles.Cajero, Roles.Cliente })
            {
                if (User.IsInRole(role.ToString()))
                {
                    return role;
                }
            }
            return null;
        }
        private IActionResult RedirectToRoleHome(Roles role) => Redirect(GetRoleHomeUrl(role));
        private string GetRoleHomeUrl(Roles role) => role switch
        {
            Roles.Administrador => Url.Action("Index", "AdminHome")!,
            Roles.Cajero => Url.Action("Index", "CashierHome")!,
            Roles.Cliente => Url.Action("Index", "ClientHome")!,
            _ => Url.Action(nameof(Login))!
        };
        private const string UnauthorizedAccessMessage = "No tiene permiso para acceder a esta sección.";
        #endregion
    }
}