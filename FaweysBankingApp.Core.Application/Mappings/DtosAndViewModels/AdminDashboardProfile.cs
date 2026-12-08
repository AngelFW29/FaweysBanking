using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Dashboard;
using FaweysBankingApp.Core.Application.ViewModels.Dashboard;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class AdminDashboardProfile : Profile
    {
        public AdminDashboardProfile()
        {
            CreateMap<AdminDashboardDto, AdminDashboardViewModel>();
        }
    }
}
