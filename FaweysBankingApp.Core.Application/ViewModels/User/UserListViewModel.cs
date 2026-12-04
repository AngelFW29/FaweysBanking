using FaweysBankingApp.Core.Application.Common;

namespace FaweysBankingApp.Core.Application.ViewModels.User
{
    public class UserListViewModel
    {
        public PagedResult<UserViewModel> Users { get; set; } = new();
        public string? SelectedRole { get; set; }
    }
}