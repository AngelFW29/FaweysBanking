using System.Security.Claims;
using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Models.Shared;
using FaweysBankingApp.Models.Cashier;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Cajero))]
    public class CashierHomeController : Controller
    {
        private readonly ICashierService _cashierService;
        private readonly IBankingService _banking;

        public CashierHomeController(ICashierService cashierService, IBankingService banking)
        {
            _cashierService = cashierService;
            _banking = banking;
        }

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        public async Task<IActionResult> Index()
        {
            var dto = await _cashierService.GetHomeAsync(CurrentUserId);
            var vm = new CashierHomeViewModel
            {
                TransactionsToday = dto.TransactionsToday,
                PaymentsToday = dto.PaymentsToday,
                DepositsToday = dto.DepositsToday,
                WithdrawalsToday = dto.WithdrawalsToday
            };
            return View(vm);
        }

        [HttpGet]
        public IActionResult Deposit() => View(new DepositFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DepositPreview(DepositFormModel form)
        {
            if (!ModelState.IsValid) return View("Deposit", form);
            try
            {
                var previewDto = await _banking.PreviewDepositAsync(new CashierAccountRequest
                {
                    AccountNumber = form.AccountNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("DepositPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Deposit", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DepositConfirm(DepositFormModel form)
        {
            try
            {
                var result = await _banking.DepositAsync(new CashierAccountRequest
                {
                    AccountNumber = form.AccountNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Depósito realizado. No se pudo enviar el correo de notificación."
                    : "Depósito realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Deposit", form);
            }
        }

        [HttpGet]
        public IActionResult Withdraw() => View(new WithdrawFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawPreview(WithdrawFormModel form)
        {
            if (!ModelState.IsValid) return View("Withdraw", form);
            try
            {
                var previewDto = await _banking.PreviewWithdrawAsync(new CashierAccountRequest
                {
                    AccountNumber = form.AccountNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("WithdrawPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Withdraw", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawConfirm(WithdrawFormModel form)
        {
            try
            {
                var result = await _banking.WithdrawAsync(new CashierAccountRequest
                {
                    AccountNumber = form.AccountNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Retiro realizado. No se pudo enviar el correo de notificación."
                    : "Retiro realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Withdraw", form);
            }
        }
   
    [HttpGet]
        public IActionResult PayCard() => View(new PayCardFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCardPreview(PayCardFormModel form)
        {
            if (!ModelState.IsValid) return View("PayCard", form);
            try
            {
                var previewDto = await _banking.PreviewPayCardAsync(new PayCardRequest
                {
                    FromAccount = form.AccountNumber,
                    CardNumber = form.CardNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("PayCardPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayCard", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCardConfirm(PayCardFormModel form)
        {
            try
            {
                var result = await _banking.PayCardAsync(new PayCardRequest
                {
                    FromAccount = form.AccountNumber,
                    CardNumber = form.CardNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Pago realizado. No se pudo enviar el correo de notificación."
                    : "Pago realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayCard", form);
            }
        }
        [HttpGet]
        public IActionResult PayLoan() => View(new PayLoanFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayLoanPreview(PayLoanFormModel form)
        {
            if (!ModelState.IsValid) return View("PayLoan", form);
            try
            {
                var previewDto = await _banking.PreviewPayLoanAsync(new PayLoanRequest
                {
                    FromAccount = form.AccountNumber,
                    LoanNumber = form.LoanNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("PayLoanPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayLoan", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayLoanConfirm(PayLoanFormModel form)
        {
            try
            {
                var result = await _banking.PayLoanAsync(new PayLoanRequest
                {
                    FromAccount = form.AccountNumber,
                    LoanNumber = form.LoanNumber,
                    Amount = form.Amount,
                    CashierId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Pago realizado. No se pudo enviar el correo de notificación."
                    : "Pago realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayLoan", form);
            }
        }

        [HttpGet]
        public IActionResult ThirdParty() => View(new ThirdPartyFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThirdPartyPreview(ThirdPartyFormModel form)
        {
            if (!ModelState.IsValid) return View("ThirdParty", form);
            try
            {
                var previewDto = await _banking.PreviewTransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.ThirdParty,
                    CashierId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("ThirdPartyPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("ThirdParty", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThirdPartyConfirm(ThirdPartyFormModel form)
        {
            try
            {
                var result = await _banking.TransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.ThirdParty,
                    CashierId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Transacción realizada. No se pudieron enviar los correos de notificación."
                    : "Transacción realizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("ThirdParty", form);
            }
        }
    }

}