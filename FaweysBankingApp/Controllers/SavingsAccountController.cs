using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Administrador))]
    public sealed class SavingsAccountController : Controller
    {
        private readonly ISavingsService _savingsService;
        private readonly IUserQueryService _userQueryService;
        private readonly IMapper _mapper;

        public SavingsAccountController(
            ISavingsService savingsService,
            IUserQueryService userQueryService,
            IMapper mapper)
        {
            _savingsService = savingsService
                ?? throw new ArgumentNullException(nameof(savingsService));
            _userQueryService = userQueryService
                ?? throw new ArgumentNullException(nameof(userQueryService));
            _mapper = mapper
                ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] SavingsAccountFilterViewModel filter,
            CancellationToken cancellationToken)
        {
            SavingsAccountFilterDto dto = _mapper.Map<SavingsAccountFilterDto>(filter);
            dto.PageSize = PaginationDefaults.MaxPageSize;

            try
            {
                PagedResult<SavingsAccountDto> page = await _savingsService.GetPagedAsync(
                    dto,
                    cancellationToken);

                SavingsAccountIndexViewModel model = new()
                {
                    Filter = filter,
                    Accounts = page.Data
                        .Select(account => _mapper.Map<SavingsAccountViewModel>(account))
                        .ToList(),
                    Page = page.Page,
                    PageSize = page.PageSize,
                    TotalPages = page.TotalPages,
                    TotalRecords = page.TotalRecords
                };

                return View(model);
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);

                return View(new SavingsAccountIndexViewModel
                {
                    Filter = filter,
                    Page = PaginationDefaults.DefaultPage,
                    PageSize = PaginationDefaults.DefaultPageSize,
                    TotalPages = 0,
                    TotalRecords = 0
                });
            }
        }

        [HttpGet]
        public Task<IActionResult> SelectClient(
            string? idCard,
            CancellationToken cancellationToken)
            => LoadSelectClientViewAsync(idCard, cancellationToken);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectClient(
            SelectClientViewModel model,
            string? idCard,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return await LoadSelectClientViewAsync(idCard, cancellationToken);
            }

            try
            {
                await _savingsService.ValidateSelectedClientAsync(
                    model.ClientId,
                    cancellationToken);

                return RedirectToAction(nameof(Create), new { clientId = model.ClientId });
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return await LoadSelectClientViewAsync(idCard, cancellationToken);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Create(
            string clientId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                TempData["Error"] = "Debe seleccionar un cliente para continuar.";
                return RedirectToAction(nameof(SelectClient));
            }

            try
            {
                await _savingsService.ValidateSelectedClientAsync(
                    clientId,
                    cancellationToken);
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(SelectClient));
            }

            await SetClientNameAsync(clientId, cancellationToken);
            return View(new SaveSecondaryAccountViewModel { ClientId = clientId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SaveSecondaryAccountViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                await SetClientNameAsync(model.ClientId, cancellationToken);
                return View(model);
            }

            try
            {
                await _savingsService.CreateSecondaryAccountAsync(
                    _mapper.Map<SaveSavingsAccountDto>(model),
                    cancellationToken);

                TempData["Ok"] = SavingsAccountSuccessMessages.SecondaryAccountCreated;
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                await SetClientNameAsync(model.ClientId, cancellationToken);
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(
            string accountNumber,
            int page = PaginationDefaults.DefaultPage,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
            {
                TempData["Error"] = SavingsAccountErrorMessages.AccountNotFound;
                return RedirectToAction(nameof(Index));
            }

            try
            {
                SavingsAccountDetailDto dto = await _savingsService.GetDetailAsync(
                    accountNumber,
                    page,
                    PaginationDefaults.MaxPageSize,
                    cancellationToken);

                return View(_mapper.Map<SavingsAccountDetailViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }
        [HttpGet]
        public async Task<IActionResult> Cancel(
            string accountNumber,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(accountNumber))
            {
                TempData["Error"] = SavingsAccountErrorMessages.AccountNotFound;
                return RedirectToAction(nameof(Index));
            }

            try
            {
                SavingsAccountDto dto = await _savingsService.ValidateCancellationAsync(
                    accountNumber,
                    cancellationToken);

                return View(_mapper.Map<CancelSavingsAccountViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ActionName("Cancel")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelConfirmed(
            string accountNumber,
            CancellationToken cancellationToken)
        {
            try
            {
                await _savingsService.CancelAsync(accountNumber, cancellationToken);
                TempData["Ok"] = SavingsAccountSuccessMessages.Cancelled;
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> LoadSelectClientViewAsync(
            string? idCard,
            CancellationToken cancellationToken)
        {
            IReadOnlyList<ClientSelectionDto> clients =
                await _savingsService.GetSelectableClientsAsync(
                    idCard,
                    cancellationToken);

            ViewBag.IdCard = idCard;

            return View(clients
                .Select(client => _mapper.Map<ClientSelectionViewModel>(client))
                .ToList());
        }

        private async Task SetClientNameAsync(
            string clientId,
            CancellationToken cancellationToken)
        {
            ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                clientId,
                cancellationToken);

            ViewBag.ClientFullName = client?.FullName ?? clientId;
        }
    }
}