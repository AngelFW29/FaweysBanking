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
            CreateMap<CreateUserViewModel, CreateUserDto>()
                .ForMember(d => d.Role, o => o.MapFrom(s => s.Role!.Value));
            CreateMap<UserDto, EditUserViewModel>();
            CreateMap<EditUserViewModel, EditUserDto>();
        }
    }
}