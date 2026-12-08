using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public sealed class LoanEntityProfile : Profile
    {
        public LoanEntityProfile()
        {
            CreateMap<Loan, LoanDto>()
                .ForMember(dest => dest.ClientFullName, opt => opt.Ignore())
                .ForMember(dest => dest.TotalInstallments, opt => opt.Ignore())
                .ForMember(dest => dest.PaidInstallments, opt => opt.Ignore())
                .ForMember(dest => dest.PendingAmount, opt => opt.Ignore())
                .ForMember(dest => dest.ClientIsLate, opt => opt.Ignore());

            CreateMap<SaveLoanDto, Loan>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.LoanNumber, opt => opt.Ignore())
                .ForMember(dest => dest.ClientId, opt => opt.Ignore())
                .ForMember(dest => dest.CapitalAmount,
                    opt => opt.MapFrom(src => src.Amount ?? 0m))
                .ForMember(dest => dest.TermInMonths,
                    opt => opt.MapFrom(src => src.TermInMonths ?? 0))
                .ForMember(dest => dest.AnnualInterestRate,
                    opt => opt.MapFrom(src => src.AnnualInterestRate ?? 0m))
                .ForMember(dest => dest.Status, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedByUserId, opt => opt.Ignore())
                .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                .ForMember(dest => dest.Installments, opt => opt.Ignore());
        }
    }
}
