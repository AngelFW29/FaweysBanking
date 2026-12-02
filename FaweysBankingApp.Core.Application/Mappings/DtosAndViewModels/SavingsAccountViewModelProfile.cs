using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Client;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class SavingsAccountViewModelProfile : Profile
    {
        public SavingsAccountViewModelProfile()
        {
            CreateMap<SavingsAccountFilterViewModel, SavingsAccountFilterDto>()
                .ForMember(dest => dest.PageSize, opt => opt.Ignore());
            CreateMap<SavingsAccountDto, SavingsAccountViewModel>();
            CreateMap<ClientSelectionDto, ClientSelectionViewModel>();

            CreateMap<SaveSecondaryAccountViewModel, SaveSavingsAccountDto>()
                .ForMember(dest => dest.InitialBalance,
                    opt => opt.MapFrom(src => src.InitialBalance ?? 0m));
        }
    }
}