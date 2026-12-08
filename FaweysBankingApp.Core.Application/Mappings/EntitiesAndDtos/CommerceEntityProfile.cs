using AutoMapper;
using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.Commerce;
using FaweysBankingApp.Core.Domain.Entities;

namespace FaweysBankingApp.Core.Application.Mappings.EntitiesAndDtos
{
    public class CommerceEntityProfile : Profile
    {
        public CommerceEntityProfile()
        {
            CreateMap<Commerce, CommerceDto>()
               .ForMember(d => d.HasAssociatedUser, o => o.MapFrom(s => s.UserId != null));

            CreateMap<Commerce, CommerceDetailDto>()
                .IncludeBase<Commerce, CommerceDto>()
                .ForMember(d => d.AssociatedUser, o => o.Ignore());

            CreateMap<PagedResult<Commerce>, PagedResult<CommerceDto>>();
        }
    }
}