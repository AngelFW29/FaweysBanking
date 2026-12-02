using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public sealed class AccountTransactionEntityProfile : Profile
    {
        public AccountTransactionEntityProfile()
        {
            CreateMap<Transaction, AccountTransactionDto>()
                .ForMember(dest => dest.Date,
                    opt => opt.MapFrom(src => src.CreatedAt))
                .ForMember(dest => dest.TransactionType,
                    opt => opt.MapFrom(src => src.Type));
        }
    }
}