using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public sealed class SavingsAccountEntityProfile : Profile
    {
        public SavingsAccountEntityProfile()
        {
            CreateMap<SavingsAccount, SavingsAccountDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore());

            CreateMap<SaveSavingsAccountDto, SavingsAccount>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.AccountNumber, opt => opt.Ignore())
                .ForMember(dest => dest.Type, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Transactions, opt => opt.Ignore())
                .ForMember(dest => dest.Balance, opt => opt.MapFrom(src => src.InitialBalance));
        }
    }
}