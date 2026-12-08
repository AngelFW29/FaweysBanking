using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Beneficiary;
using FaweysBankingApp.Core.Application.ViewModels.Beneficiary;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class BeneficiaryViewModelProfile : Profile
    {
        public BeneficiaryViewModelProfile()
        {
            CreateMap<BeneficiaryDto, BeneficiaryViewModel>();
            CreateMap<SaveBeneficiaryViewModel, BeneficiaryDto>().ReverseMap();
            CreateMap<SaveBeneficiaryViewModel, SaveBeneficiaryDto>();
        }
    }
}
