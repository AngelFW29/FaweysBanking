using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Dashboard;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Application.ViewModels.Dashboard;
using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Administrador))]
    public sealed class AdminHomeController : Controller
    {
        private readonly IReportService _reportService;
        private readonly IMapper _mapper;

        public AdminHomeController(IReportService reportService, IMapper mapper)
        {
            _reportService = reportService
                ?? throw new ArgumentNullException(nameof(reportService));
            _mapper = mapper
                ?? throw new ArgumentNullException(nameof(mapper));
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            AdminDashboardDto dto =
                await _reportService.GetAdminDashboardAsync(cancellationToken);

            AdminDashboardViewModel model =
                _mapper.Map<AdminDashboardViewModel>(dto);

            return View(model);
        }
    }
}
