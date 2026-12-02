using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.ViewModels.User;

namespace FaweysBankingApp.Core.Application.Mappings.DtosAndViewModels
{
    public class UserDtoMappingProfile : Profile
    {
        public UserDtoMappingProfile()
        {
            CreateMap<LoginViewModel, LoginDto>();
            CreateMap<ResetPasswordViewModel, ResetPasswordDto>();
            CreateMap<UserDto, UserViewModel>();
            CreateMap<PagedResult<UserDto>, PagedResult<UserViewModel>>();
        }
    }
}