using FaweysBankingApp.Core.Application.Dtos.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FaweysBankingApp.Core.Application.Interfaces
{
    public interface IAccountService
    {
        Task<AccountResultDto> ActivateAccountAsync(string token, CancellationToken cancellationToken = default);
    }
}
