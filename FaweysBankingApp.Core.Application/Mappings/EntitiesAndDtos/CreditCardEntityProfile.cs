using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.CreditCard;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public sealed class CreditCardEntityProfile : Profile
    {
        public CreditCardEntityProfile()
        {
            CreateMap<CreditCard, CreditCardDto>()
                .ForMember(dest => dest.MaskedCardNumber,
                    opt => opt.MapFrom(src => CardNumberMasker.Mask(src.CardNumber)))
                .ForMember(dest => dest.LastFourDigits,
                    opt => opt.MapFrom(src => CardNumberMasker.LastFour(src.CardNumber)))
                .ForMember(dest => dest.AvailableCredit,
                    opt => opt.MapFrom(src => src.CreditLimit - src.CurrentDebt))
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore());

            CreateMap<SaveCreditCardDto, CreditCard>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.CardNumber, opt => opt.Ignore())
                .ForMember(dest => dest.CvcHash, opt => opt.Ignore())
                .ForMember(dest => dest.ExpirationDate, opt => opt.Ignore())
                .ForMember(dest => dest.CurrentDebt, opt => opt.Ignore())
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.ClientId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Consumptions, opt => opt.Ignore())
                .ForMember(dest => dest.CreditLimit,
                    opt => opt.MapFrom(src => src.CreditLimit ?? 0m));
        }
    }
}
