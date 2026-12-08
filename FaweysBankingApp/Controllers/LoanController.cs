using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Common.Messages;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.Exceptions;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.Loan;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Administrador))]
    public sealed class LoanController : Controller
    {
        private readonly ILoanService _loanService;
        private readonly IUserQueryService _userQueryService;
        private readonly IMapper _mapper;

        public LoanController(
            ILoanService loanService,
            IUserQueryService userQueryService,
            IMapper mapper)
        {
            _loanService = loanService
                ?? throw new ArgumentNullException(nameof(loanService));
            _userQueryService = userQueryService
                ?? throw new ArgumentNullException(nameof(userQueryService));
            _mapper = mapper
                ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] LoanFilterViewModel filter,
            CancellationToken cancellationToken)
        {
            LoanFilterDto dto = _mapper.Map<LoanFilterDto>(filter);
            dto.PageSize = PaginationDefaults.MaxPageSize;

            try
            {
                PagedResult<LoanDto> page = await _loanService.GetPagedAsync(
                    dto,
                    cancellationToken);

                LoanIndexViewModel model = new()
                {
                    Filter = filter,
                    Loans = page.Data
                        .Select(loan => _mapper.Map<LoanViewModel>(loan))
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

                return View(new LoanIndexViewModel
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
            SelectClientForLoanViewModel model,
            string? idCard,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return await LoadSelectClientViewAsync(idCard, cancellationToken);
            }

            try
            {
                await _loanService.ValidateSelectedClientAsync(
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
                TempData["Error"] = LoanMessages.ClientRequired;
                return RedirectToAction(nameof(SelectClient));
            }

            try
            {
                await _loanService.ValidateSelectedClientAsync(
                    clientId,
                    cancellationToken);
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(SelectClient));
            }

            await SetClientNameAsync(clientId, cancellationToken);

            return View(new AssignLoanViewModel
            {
                ClientId = clientId,
                TermInMonths = 6,
                AnnualInterestRate = 0m
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            AssignLoanViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                await SetClientNameAsync(model.ClientId, cancellationToken);
                return View(model);
            }

            try
            {
                LoanOperationResultDto result = await _loanService.CreateAsync(
                    _mapper.Map<SaveLoanDto>(model),
                    riskConfirmed: false,
                    cancellationToken);

                if (result.RequiresConfirmation)
                {
                    return RedirectToAction(nameof(RiskWarning), new
                    {
                        clientId = model.ClientId,
                        termInMonths = model.TermInMonths,
                        amount = model.Amount,
                        annualInterestRate = model.AnnualInterestRate
                    });
                }

                SetResultMessages(
                    result,
                    LoanSuccessMessages.Assigned,
                    LoanMessages.NotificationFailedAfterAssignment);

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
        public async Task<IActionResult> RiskWarning(
            string clientId,
            int termInMonths,
            decimal amount,
            decimal annualInterestRate,
            CancellationToken cancellationToken)
        {
            try
            {
                LoanRiskAssessmentDto assessment = await _loanService.EvaluateRiskAsync(
                    new SaveLoanDto
                    {
                        ClientId = clientId,
                        TermInMonths = termInMonths,
                        Amount = amount,
                        AnnualInterestRate = annualInterestRate
                    },
                    cancellationToken);

                ClientSummaryDto? client = await _userQueryService.GetClientByIdAsync(
                    clientId,
                    cancellationToken);

                return View(new LoanRiskWarningViewModel
                {
                    ClientId = clientId,
                    ClientFullName = client?.FullName ?? clientId,
                    TermInMonths = termInMonths,
                    Amount = amount,
                    AnnualInterestRate = annualInterestRate,
                    Message = assessment.WarningMessage ?? LoanMessages.HighRiskCurrent
                });
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ActionName("RiskWarning")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RiskWarningConfirmed(
            LoanRiskWarningViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                LoanOperationResultDto result = await _loanService.CreateAsync(
                    new SaveLoanDto
                    {
                        ClientId = model.ClientId,
                        TermInMonths = model.TermInMonths,
                        Amount = model.Amount,
                        AnnualInterestRate = model.AnnualInterestRate
                    },
                    riskConfirmed: true,
                    cancellationToken);

                SetResultMessages(
                    result,
                    LoanSuccessMessages.Assigned,
                    LoanMessages.NotificationFailedAfterAssignment);
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(
            int loanId,
            CancellationToken cancellationToken)
        {
            try
            {
                LoanDetailDto dto = await _loanService.GetDetailAsync(
                    loanId,
                    cancellationToken);

                return View(_mapper.Map<LoanDetailViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditRate(
            int loanId,
            CancellationToken cancellationToken)
        {
            try
            {
                LoanDto dto = await _loanService.GetForEditAsync(
                    loanId,
                    cancellationToken);

                return View(_mapper.Map<EditLoanRateViewModel>(dto));
            }
            catch (BusinessException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRate(
            EditLoanRateViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return await ReloadEditRateViewAsync(model, cancellationToken);
            }

            try
            {
                LoanOperationResultDto result = await _loanService.UpdateRateAsync(
                    model.LoanId,
                    _mapper.Map<UpdateLoanRateDto>(model),
                    cancellationToken);

                SetResultMessages(
                    result,
                    LoanSuccessMessages.RateUpdated,
                    LoanMessages.NotificationFailedAfterRateUpdate);

                return RedirectToAction(nameof(Index));
            }
            catch (BusinessException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
                return await ReloadEditRateViewAsync(model, cancellationToken);
            }
        }

        private async Task<IActionResult> LoadSelectClientViewAsync(
            string? idCard,
            CancellationToken cancellationToken)
        {
            LoanClientSelectionDto dto = await _loanService.GetClientSelectionAsync(
                idCard,
                cancellationToken);

            ViewBag.IdCard = idCard;

            return View(_mapper.Map<LoanClientSelectionViewModel>(dto));
        }

        private async Task<IActionResult> ReloadEditRateViewAsync(
            EditLoanRateViewModel model,
            CancellationToken cancellationToken)
        {
            try
            {
                LoanDto dto = await _loanService.GetForEditAsync(
                    model.LoanId,
                    cancellationToken);

                EditLoanRateViewModel viewModel =
                    _mapper.Map<EditLoanRateViewModel>(dto);

                viewModel.AnnualInterestRate = model.AnnualInterestRate;
                return View(viewModel);
            }
            catch (BusinessException)
            {
                return View(model);
            }
        }

        private void SetResultMessages(
            LoanOperationResultDto result,
            string successMessage,
            string notificationFailureMessage)
        {
            TempData["Ok"] = successMessage;

            if (!result.NotificationSent)
            {
                TempData["Warning"] = notificationFailureMessage;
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
