using AutoMapper;
using FaweysBankingApp.Core.Application.Dtos.Loan;
using FaweysBankingApp.Core.Application.ViewModels.Loan;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public sealed class LoanViewModelProfile : Profile
    {
        public LoanViewModelProfile()
        {
            CreateMap<LoanFilterViewModel, LoanFilterDto>()
                .ForMember(dest => dest.PageSize, opt => opt.Ignore());

            CreateMap<AssignLoanViewModel, SaveLoanDto>();
            CreateMap<EditLoanRateViewModel, UpdateLoanRateDto>();

            CreateMap<LoanDto, LoanViewModel>();

            CreateMap<LoanDto, EditLoanRateViewModel>()
                .ForMember(dest => dest.LoanId, opt => opt.MapFrom(src => src.Id));

            CreateMap<LoanInstallmentDto, LoanInstallmentViewModel>();

            CreateMap<LoanDetailDto, LoanDetailViewModel>()
                .ForMember(dest => dest.Id,
                    opt => opt.MapFrom(src => src.Loan.Id))
                .ForMember(dest => dest.LoanNumber,
                    opt => opt.MapFrom(src => src.Loan.LoanNumber))
                .ForMember(dest => dest.ClientFullName,
                    opt => opt.MapFrom(src => src.Loan.ClientFullName))
                .ForMember(dest => dest.CapitalAmount,
                    opt => opt.MapFrom(src => src.Loan.CapitalAmount))
                .ForMember(dest => dest.AnnualInterestRate,
                    opt => opt.MapFrom(src => src.Loan.AnnualInterestRate))
                .ForMember(dest => dest.TermInMonths,
                    opt => opt.MapFrom(src => src.Loan.TermInMonths))
                .ForMember(dest => dest.StatusText,
                    opt => opt.MapFrom(src => src.Loan.Status ==
                        FaweysBankingApp.Core.Domain.Common.Enums.LoanStatus.Active
                            ? "Activo"
                            : "Completado"))
                .ForMember(dest => dest.ClientStatusText,
                    opt => opt.MapFrom(src => src.Loan.ClientIsLate ? "En mora" : "Al día"))
                .ForMember(dest => dest.PendingAmount,
                    opt => opt.MapFrom(src => src.Loan.PendingAmount))
                .ForMember(dest => dest.Installments,
                    opt => opt.MapFrom(src => src.Installments));

            CreateMap<LoanClientSelectionDto, LoanClientSelectionViewModel>();
        }
    }
}
