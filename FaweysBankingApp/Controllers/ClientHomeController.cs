using System.Security.Claims;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Operations;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FaweysBankingApp.Models.Client;
using FaweysBankingApp.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Cliente))]
    public class ClientHomeController : Controller
    {
        private readonly IClientService _clientService;
        private readonly IBankingService _banking;
        private readonly IGenericRepository<CreditCard> _cards;


        public ClientHomeController(IClientService clientService, IBankingService banking, IGenericRepository<CreditCard> cards)
        {
            _clientService = clientService;
            _banking = banking;
            _cards = cards;

        }

        private string CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        public async Task<IActionResult> Index()
        {
            var dto = await _clientService.GetHomeAsync(CurrentUserId);
            var vm = new ClientHomeViewModel
            {
                Accounts = dto.Accounts.Select(a => new ClientAccountViewModel
                {
                    AccountNumber = a.AccountNumber,
                    Balance = a.Balance,
                    Type = a.Type,
                    Status = a.Status
                }).ToList(),
                Loans = dto.Loans.Select(l => new ClientLoanViewModel
                {
                    LoanNumber = l.LoanNumber,
                    CapitalAmount = l.CapitalAmount,
                    PendingAmount = l.PendingAmount,
                    Status = l.Status,
                    PaidInstallments = l.PaidInstallments,
                    TotalInstallments = l.TotalInstallments
                }).ToList(),
                Cards = dto.Cards.Select(c => new ClientCardViewModel
                {
                    MaskedNumber = c.MaskedNumber,
                    CreditLimit = c.CreditLimit,
                    CurrentDebt = c.CurrentDebt,
                    AvailableCredit = c.AvailableCredit,
                    Status = c.Status
                }).ToList()
            };
            return View(vm);
        }

        // Beneficiarios
        [HttpGet]
        public async Task<IActionResult> Beneficiaries()
        {
            var list = await _clientService.GetBeneficiariesAsync(CurrentUserId);
            var vm = new BeneficiariesViewModel
            {
                Items = list.Select(b => new BeneficiaryItemViewModel
                {
                    Id = b.Id,
                    AccountNumber = b.AccountNumber,
                    BeneficiaryName = b.BeneficiaryName
                }).ToList()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BeneficiaryAdd(string accountNumber)
        {
            try
            {
                await _clientService.AddBeneficiaryAsync(CurrentUserId, accountNumber);
                TempData["Ok"] = "Beneficiario agregado correctamente.";
            }
            catch (BusinessException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Beneficiaries));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BeneficiaryRemove(int id)
        {
            try
            {
                await _clientService.RemoveBeneficiaryAsync(CurrentUserId, id);
                TempData["Ok"] = "Beneficiario eliminado.";
            }
            catch (BusinessException ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Beneficiaries));
        }

        // Transacción Express
        [HttpGet]
        public IActionResult Express() => View(new ExpressFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExpressPreview(ExpressFormModel form)
        {
            if (!ModelState.IsValid) return View("Express", form);
            try
            {
                var previewDto = await _banking.PreviewTransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.Express,
                    ActorUserId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("ExpressPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Express", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExpressConfirm(ExpressFormModel form)
        {
            try
            {
                var result = await _banking.TransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.Express,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Transacción realizada. No se pudieron enviar los correos de notificación."
                    : "Transacción realizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("Express", form);
            }
        }

        // Pago a tarjeta (cliente)
        [HttpGet]
        public IActionResult PayCard() => View(new PayCardClientFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayCardPreview(PayCardClientFormModel form)
        {
            if (!ModelState.IsValid) return View("PayCard", form);
            try
            {
                var previewDto = await _banking.PreviewPayCardAsync(new PayCardRequest
                {
                    FromAccount = form.AccountNumber,
                    CardNumber = form.CardNumber,
                    Amount = form.Amount,
                    ActorUserId = CurrentUserId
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
        public async Task<IActionResult> PayCardConfirm(PayCardClientFormModel form)
        {
            try
            {
                var result = await _banking.PayCardAsync(new PayCardRequest
                {
                    FromAccount = form.AccountNumber,
                    CardNumber = form.CardNumber,
                    Amount = form.Amount,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Pago realizado. No se pudo enviar el correo."
                    : "Pago realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayCard", form);
            }
        }

        // Pago a préstamo (cliente)
        [HttpGet]
        public IActionResult PayLoan() => View(new PayLoanClientFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayLoanPreview(PayLoanClientFormModel form)
        {
            if (!ModelState.IsValid) return View("PayLoan", form);
            try
            {
                var previewDto = await _banking.PreviewPayLoanAsync(new PayLoanRequest
                {
                    FromAccount = form.AccountNumber,
                    LoanNumber = form.LoanNumber,
                    Amount = form.Amount,
                    ActorUserId = CurrentUserId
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
        public async Task<IActionResult> PayLoanConfirm(PayLoanClientFormModel form)
        {
            try
            {
                var result = await _banking.PayLoanAsync(new PayLoanRequest
                {
                    FromAccount = form.AccountNumber,
                    LoanNumber = form.LoanNumber,
                    Amount = form.Amount,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Pago realizado. No se pudo enviar el correo."
                    : "Pago realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("PayLoan", form);
            }
        }

        // Transferencia a beneficiario
        [HttpGet]
        public async Task<IActionResult> TransferToBeneficiary()
        {
            var vm = new TransferToBeneficiaryViewModel();
            await PopulateBeneficiaryDropdownsAsync(vm);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferToBeneficiaryPreview(TransferToBeneficiaryViewModel form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateBeneficiaryDropdownsAsync(form);
                return View("TransferToBeneficiary", form);
            }
            try
            {
                var previewDto = await _banking.PreviewTransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    BeneficiaryId = form.BeneficiaryId,
                    Amount = form.Amount,
                    Mode = TransferMode.Beneficiary,
                    ActorUserId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("TransferToBeneficiaryPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateBeneficiaryDropdownsAsync(form);
                return View("TransferToBeneficiary", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TransferToBeneficiaryConfirm(TransferToBeneficiaryViewModel form)
        {
            try
            {
                var result = await _banking.TransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    BeneficiaryId = form.BeneficiaryId,
                    Amount = form.Amount,
                    Mode = TransferMode.Beneficiary,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Transferencia realizada. No se pudieron enviar los correos."
                    : "Transferencia realizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateBeneficiaryDropdownsAsync(form);
                return View("TransferToBeneficiary", form);
            }
        }

        private async Task PopulateBeneficiaryDropdownsAsync(TransferToBeneficiaryViewModel vm)
        {
            var home = await _clientService.GetHomeAsync(CurrentUserId);
            var bens = await _clientService.GetBeneficiariesAsync(CurrentUserId);

            vm.Accounts = home.Accounts.Select(a => new SelectListItem
            {
                Value = a.AccountNumber,
                Text = $"{a.AccountNumber} (RD${a.Balance:N2})"
            }).ToList();

            vm.Beneficiaries = bens.Select(b => new SelectListItem
            {
                Value = b.Id.ToString(),
                Text = $"{b.BeneficiaryName} - {b.AccountNumber}"
            }).ToList();
        }

        // Transferencia entre cuentas propias
        [HttpGet]
        public async Task<IActionResult> OwnTransfer()
        {
            var vm = new OwnTransferViewModel();
            await PopulateOwnTransferDropdownsAsync(vm);
            if (vm.Accounts.Count < 2)
            {
                TempData["Error"] = "Debe tener al menos dos cuentas de ahorro activas para realizar una transferencia entre cuentas.";
                return RedirectToAction(nameof(Index));
            }
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OwnTransferPreview(OwnTransferViewModel form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateOwnTransferDropdownsAsync(form);
                return View("OwnTransfer", form);
            }
            try
            {
                var previewDto = await _banking.PreviewTransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.Own,
                    ActorUserId = CurrentUserId
                });
                var vm = new PreviewViewModel { Message = previewDto.Message, Lines = previewDto.Lines };
                ViewBag.Form = form;
                return View("OwnTransferPreview", vm);
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateOwnTransferDropdownsAsync(form);
                return View("OwnTransfer", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OwnTransferConfirm(OwnTransferViewModel form)
        {
            try
            {
                var result = await _banking.TransferAsync(new TransferRequest
                {
                    FromAccount = form.FromAccount,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    Mode = TransferMode.Own,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Transferencia realizada. No se pudieron enviar los correos."
                    : "Transferencia realizada correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                await PopulateOwnTransferDropdownsAsync(form);
                return View("OwnTransfer", form);
            }
        }

        private async Task PopulateOwnTransferDropdownsAsync(OwnTransferViewModel vm)
        {
            var home = await _clientService.GetHomeAsync(CurrentUserId);
            var all = home.Accounts.Select(a => new SelectListItem
            {
                Value = a.AccountNumber,
                Text = $"{a.AccountNumber} (RD${a.Balance:N2})"
            }).ToList();

            vm.Accounts = all;

            // Excluir la cuenta seleccionada como origen de los destinos
            vm.DestinationAccounts = string.IsNullOrEmpty(vm.FromAccount)
                ? all
                : all.Where(x => x.Value != vm.FromAccount).ToList();
        }

        // Avance de efectivo
        [HttpGet]
        public IActionResult CashAdvance() => View(new CashAdvanceFormModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CashAdvancePreview(CashAdvanceFormModel form)
        {
            if (!ModelState.IsValid) return View("CashAdvance", form);
            try
            {
                var cards = await _cards.FindAsync(c => c.CardNumber == form.CardNumber);
                var card = cards.FirstOrDefault();
                if (card is null || card.ClientId != CurrentUserId)
                    throw new BusinessException("El número de tarjeta no corresponde a una tarjeta válida.");

                var interest = Math.Round(form.Amount * 0.0625m, 2);
                var total = Math.Round(form.Amount + interest, 2);
                var available = card.CreditLimit - card.CurrentDebt;

                if (total > available)
                    throw new BusinessException("El avance solicitado excede el crédito disponible de la tarjeta seleccionada.");

                ViewBag.Form = form;
                ViewBag.Interest = interest;
                ViewBag.Total = total;
                return View("CashAdvancePreview");
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("CashAdvance", form);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CashAdvanceConfirm(CashAdvanceFormModel form)
        {
            try
            {
                var cards = await _cards.FindAsync(c => c.CardNumber == form.CardNumber);
                var card = cards.FirstOrDefault();
                if (card is null || card.ClientId != CurrentUserId)
                    throw new BusinessException("El número de tarjeta no corresponde a una tarjeta válida.");

                var result = await _banking.CashAdvanceAsync(new CashAdvanceRequest
                {
                    CardId = card.Id,
                    ToAccount = form.ToAccount,
                    Amount = form.Amount,
                    ActorUserId = CurrentUserId
                });
                TempData["Ok"] = result.EmailFailed
                    ? "Avance realizado. No se pudo enviar el correo."
                    : "Avance realizado correctamente.";
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View("CashAdvance", form);
            }
        }
    }
}