using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Application.ViewModels.CreditCard;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class CreditCardViewModelProfile : Profile
    {
        public CreditCardViewModelProfile()
        {
            CreateMap<CardFilterViewModel, CardFilterDto>()
                .ForMember(dest => dest.PageSize, opt => opt.Ignore());
            CreateMap<AssignCreditCardViewModel, SaveCreditCardDto>();
            CreateMap<EditCreditLimitViewModel, UpdateCreditLimitDto>();

            CreateMap<CreditCardDto, CreditCardViewModel>();

            CreateMap<CreditCardDto, EditCreditLimitViewModel>()
                .ForMember(dest => dest.CardId, opt => opt.MapFrom(src => src.Id));

            CreateMap<CreditCardDto, CancelCreditCardViewModel>()
                .ForMember(dest => dest.CardId, opt => opt.MapFrom(src => src.Id))
                .ForMember(dest => dest.ConfirmationMessage, opt => opt.Ignore());

            CreateMap<CardClientSelectionDto, CardClientSelectionViewModel>();

            CreateMap<CardConsumptionDto, CardConsumptionViewModel>();

            CreateMap<CardDetailDto, CardDetailViewModel>()
                .ForMember(dest => dest.Id,
                    opt => opt.MapFrom(src => src.Card.Id))
                .ForMember(dest => dest.MaskedCardNumber,
                    opt => opt.MapFrom(src => src.Card.MaskedCardNumber))
                .ForMember(dest => dest.ClientFullName,
                    opt => opt.MapFrom(src => src.Card.ClientFullName))
                .ForMember(dest => dest.CreditLimit,
                    opt => opt.MapFrom(src => src.Card.CreditLimit))
                .ForMember(dest => dest.AvailableCredit,
                    opt => opt.MapFrom(src => src.Card.AvailableCredit))
                .ForMember(dest => dest.CurrentDebt,
                    opt => opt.MapFrom(src => src.Card.CurrentDebt))
                .ForMember(dest => dest.ExpirationDate,
                    opt => opt.MapFrom(src => src.Card.ExpirationDate))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(src => src.Card.Status))
                .ForMember(dest => dest.Consumptions,
                    opt => opt.MapFrom(src => src.Consumptions.Data))
                .ForMember(dest => dest.Page,
                    opt => opt.MapFrom(src => src.Consumptions.Page))
                .ForMember(dest => dest.PageSize,
                    opt => opt.MapFrom(src => src.Consumptions.PageSize))
                .ForMember(dest => dest.TotalPages,
                    opt => opt.MapFrom(src => src.Consumptions.TotalPages))
                .ForMember(dest => dest.TotalRecords,
                    opt => opt.MapFrom(src => src.Consumptions.TotalRecords));
        }
    }
}
