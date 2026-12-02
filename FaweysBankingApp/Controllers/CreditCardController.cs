using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.CreditCard;
using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Administrador))]
    public sealed class CreditCardController : Controller
    {
        private readonly ICardService _cardService;
        private readonly IUserQueryService _userQueryService;
        private readonly IMapper _mapper;

        public CreditCardController(
            ICardService cardService,
            IUserQueryService userQueryService,
            IMapper mapper)
        {
            _cardService = cardService
                ?? throw new ArgumentNullException(nameof(cardService));
            _userQueryService = userQueryService
                ?? throw new ArgumentNullException(nameof(userQueryService));
            _mapper = mapper
                ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] CardFilterViewModel filter,
            CancellationToken cancellationToken)
        {
            CardFilterDto dto = _mapper.Map<CardFilterDto>(filter);
            dto.PageSize = PaginationDefaults.MaxPageSize;

            try
            {
                PagedResult<CreditCardDto> page = await _cardService.GetPagedAsync(
                    dto,
                    cancellationToken);

                CardIndexViewModel model = new()
                {
                    Filter = filter,
                    Cards = page.Data
                        .Select(card => _mapper.Map<CreditCardViewModel>(card))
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

                return View(new CardIndexViewModel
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
                await _cardService.ValidateSelectedClientAsync(
                    model.ClientId,
                    cancellationToken);

                return RedirectToAction(nameof(Assign), new { clientId = model.ClientId });
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return await LoadSelectClientViewAsync(idCard, cancellationToken);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Assign(
            string clientId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                TempData["Error"] = CardMessages.ClientRequired;
                return RedirectToAction(nameof(SelectClient));
            }

            try
            {
                await _cardService.ValidateSelectedClientAsync(
                    clientId,
                    cancellationToken);
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(SelectClient));
            }

            await SetClientNameAsync(clientId, cancellationToken);
            return View(new AssignCreditCardViewModel { ClientId = clientId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
            AssignCreditCardViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                await SetClientNameAsync(model.ClientId, cancellationToken);
                return View(model);
            }

            try
            {
                CardOperationResultDto result = await _cardService.AssignCardAsync(
                    _mapper.Map<SaveCreditCardDto>(model),
                    cancellationToken);

                TempData["Ok"] = CardSuccessMessages.Assigned;

                if (!result.NotificationSent)
                {
                    TempData["Warning"] = CardMessages.NotificationFailedAfterAssignment;
                }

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
            int cardId,
            int page = PaginationDefaults.DefaultPage,
            CancellationToken cancellationToken = default)
        {
            try
            {
                CardDetailDto dto = await _cardService.GetDetailAsync(
                    cardId,
                    page,
                    PaginationDefaults.MaxPageSize,
                    cancellationToken);

                return View(_mapper.Map<CardDetailViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditLimit(
            int cardId,
            CancellationToken cancellationToken)
        {
            try
            {
                CreditCardDto dto = await _cardService.GetForEditAsync(
                    cardId,
                    cancellationToken);

                return View(_mapper.Map<EditCreditLimitViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLimit(
            EditCreditLimitViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return await ReloadEditLimitViewAsync(model, cancellationToken);
            }

            try
            {
                CardOperationResultDto result = await _cardService.UpdateCreditLimitAsync(
                    model.CardId,
                    _mapper.Map<UpdateCreditLimitDto>(model),
                    cancellationToken);

                TempData["Ok"] = CardSuccessMessages.LimitUpdated;

                if (!result.NotificationSent)
                {
                    TempData["Warning"] = CardMessages.NotificationFailedAfterLimitUpdate;
                }

                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return await ReloadEditLimitViewAsync(model, cancellationToken);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Cancel(
            int cardId,
            CancellationToken cancellationToken)
        {
            try
            {
                CreditCardDto dto = await _cardService.GetForCancellationAsync(
                    cardId,
                    cancellationToken);

                return View(_mapper.Map<CancelCreditCardViewModel>(dto));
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
            int cardId,
            CancellationToken cancellationToken)
        {
            try
            {
                await _cardService.CancelCardAsync(cardId, cancellationToken);
                TempData["Ok"] = CardSuccessMessages.Cancelled;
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
            CardClientSelectionDto dto = await _cardService.GetClientSelectionAsync(
                idCard,
                cancellationToken);

            ViewBag.IdCard = idCard;

            return View(_mapper.Map<CardClientSelectionViewModel>(dto));
        }

        private async Task<IActionResult> ReloadEditLimitViewAsync(
            EditCreditLimitViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                CreditCardDto dto = await _cardService.GetForEditAsync(
                    model.CardId,
                    cancellationToken);

                EditCreditLimitViewModel viewModel =
                    _mapper.Map<EditCreditLimitViewModel>(dto);

                viewModel.CreditLimit = model.CreditLimit;
                return View(viewModel);
            }
            catch (BusinessException)
            {
                return View(model);
            }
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
