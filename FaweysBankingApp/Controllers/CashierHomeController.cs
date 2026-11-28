using FaweysBankingApp.Core.Domain.Common.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FaweysBankingApp.Controllers
{
    [Authorize(Roles = nameof(Roles.Cajero))]
    public class CashierHomeController : Controller
    {
        public IActionResult Index() => View();
    }
}