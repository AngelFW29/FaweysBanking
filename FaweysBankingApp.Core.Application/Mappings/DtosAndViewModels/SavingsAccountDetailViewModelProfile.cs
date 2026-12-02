using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.SavingsAccount;
using FaweysBankingApp.Core.Application.ViewModels.SavingsAccount;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class SavingsAccountDetailViewModelProfile : Profile
    {
        public SavingsAccountDetailViewModelProfile()
        {
            CreateMap<AccountTransactionDto, AccountTransactionViewModel>()
                .ForMember(dest => dest.Type,
                    opt => opt.MapFrom(src => EnumDisplay.For(src.TransactionType)))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => EnumDisplay.For(src.Status)));

            CreateMap<SavingsAccountDetailDto, SavingsAccountDetailViewModel>()
                .ForMember(dest => dest.Type,
                    opt => opt.MapFrom(src => EnumDisplay.For(src.Type)))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => EnumDisplay.For(src.Status)))
                .ForMember(dest => dest.Transactions,
                    opt => opt.MapFrom(src => src.Transactions.Data))
                .ForMember(dest => dest.Page,
                    opt => opt.MapFrom(src => src.Transactions.Page))
                .ForMember(dest => dest.PageSize,
                    opt => opt.MapFrom(src => src.Transactions.PageSize))
                .ForMember(dest => dest.TotalPages,
                    opt => opt.MapFrom(src => src.Transactions.TotalPages))
                .ForMember(dest => dest.TotalRecords,
                    opt => opt.MapFrom(src => src.Transactions.TotalRecords));

            CreateMap<SavingsAccountDto, CancelSavingsAccountViewModel>();
        }
    }
}