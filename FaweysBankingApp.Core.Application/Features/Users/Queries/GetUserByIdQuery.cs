using FaweysBankingApp.Core.Application.Dtos.User;
using FaweysBankingApp.Core.Application.Interfaces;
using FaweysBankingApp.Core.Domain.Common.Enums;
using FaweysBankingApp.Core.Domain.Interfaces;
using MediatR;

namespace FaweysBankingApp.Core.Application.Features.Users.Queries
{
    public record GetUserByIdQuery(string Id) : IRequest<UserDetailDto>;
    public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDetailDto>
    {
        private readonly IApiUserService _apiUserService;
        private readonly ISavingsAccountRepository _savingsAccounts;

        public GetUserByIdQueryHandler(IApiUserService apiUserService, ISavingsAccountRepository savingsAccounts)
        {
            _apiUserService = apiUserService;
            _savingsAccounts = savingsAccounts;
        }
        public async Task<UserDetailDto> Handle(GetUserByIdQuery query, CancellationToken cancellationToken)
        {
            var detail = await _apiUserService.GetDetailAsync(query.Id, cancellationToken);
            var account = await _savingsAccounts.GetActivePrimaryByClientAsync(query.Id, cancellationToken);

            if (account is not null)
            {
                detail.MainAccount = new MainAccountDto
                {
                    AccountNumber = account.AccountNumber,
                    Balance = account.Balance,
                    IsPrincipal = account.Type == AccountType.Primary,
                    Status = account.Status == AccountStatus.Active ? "Activa" : "Cancelada"
                };
            }

            return detail;
        }
    }

}