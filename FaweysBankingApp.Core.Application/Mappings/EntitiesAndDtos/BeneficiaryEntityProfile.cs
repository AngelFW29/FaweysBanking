using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Beneficiary;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public sealed class BeneficiaryEntityProfile : Profile
    {
        public BeneficiaryEntityProfile()
        {
            CreateMap<Beneficiary, BeneficiaryDto>()
                .ForMember(dest => dest.FirstName, opt => opt.Ignore())
                .ForMember(dest => dest.LastName, opt => opt.Ignore());

            CreateMap<SaveBeneficiaryDto, Beneficiary>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.ClientId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore());
        }
    }
}
