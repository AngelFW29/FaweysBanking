using FaweysBankingApp.Core.Application.Common;
using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Entities;
using FaweysBankingApp.Core.Domain.Interfaces;
using FluentValidation;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Users.Queries
{
    public class GetCommerceUsersQuery : IRequest<PagedResult<CommerceUserDto>>
    {
        /// <summary>Número de página que se desea consultar. Por defecto 1.</summary>
        public int Page { get; set; } = PaginationDefaults.DefaultPage;

        /// <summary>Cantidad de registros por página. Por defecto 20; el máximo permitido es 20.</summary>
        public int PageSize { get; set; } = PaginationDefaults.DefaultPageSize;
    }
    public class GetCommerceUsersQueryValidator : AbstractValidator<GetCommerceUsersQuery>
    {
        public GetCommerceUsersQueryValidator()
        {
            RuleFor(c => c.Page)
                .GreaterThan(0).WithMessage("El parámetro page debe ser mayor que cero.");

            RuleFor(c => c.PageSize)
                .GreaterThan(0).WithMessage("El parámetro pageSize debe ser mayor que cero.")
                .LessThanOrEqualTo(PaginationDefaults.MaxPageSize)
                .WithMessage($"El valor máximo permitido para pageSize debe ser {PaginationDefaults.MaxPageSize}.");
        }

    }
    public class GetCommerceUsersQueryHandler : IRequestHandler<GetCommerceUsersQuery, PagedResult<CommerceUserDto>>
    {
        private readonly IApiUserService _apiUserService;
        private readonly IGenericRepository<Commerce> _commerces;
        public GetCommerceUsersQueryHandler(IApiUserService apiUserService, IGenericRepository<Commerce> commerces)
        {
            _apiUserService = apiUserService;
            _commerces = commerces;
        }
        public async Task<PagedResult<CommerceUserDto>> Handle(GetCommerceUsersQuery query, CancellationToken cancellationToken)
        {
            var users = await _apiUserService.GetCommerceUsersPagedAsync(query.Page, query.PageSize, cancellationToken);

            var userIds = users.Data.Select(u => u.Id).ToList();
            var commercesByUser = new Dictionary<string, Commerce>();

            if (userIds.Count > 0)
            {
                var commerces = await _commerces.FindAsync(c => c.UserId != null && userIds.Contains(c.UserId), cancellationToken);

                commercesByUser = commerces.ToDictionary(c => c.UserId!);
            }

            var data = users.Data.Select(user =>
            {
                commercesByUser.TryGetValue(user.Id, out var commerce);

                return new CommerceUserDto
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    IdCard = user.IdCard,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Email = user.Email,
                    Role = user.Role,
                    IsActive = user.IsActive,
                    CommerceId = commerce?.Id,
                    CommerceName = commerce?.Name
                };
            }).ToList();

            return new PagedResult<CommerceUserDto>
            {
                Page = users.Page,
                PageSize = users.PageSize,
                TotalRecords = users.TotalRecords,
                Data = data
            };
        }

    }
}