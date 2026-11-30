using System.Security.Claims;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Models.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Cliente))]
    public class ClientHomeController : Controller
    {
        private readonly IClientService _clientService;
        public ClientHomeController(IClientService clientService) => _clientService = clientService;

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
    }
}