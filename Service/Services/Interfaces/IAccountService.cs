using Domain.Entities;
using Microsoft.EntityFrameworkCore.Internal;
using Service.Helpers.DTOs.Account;
using Service.Helpers.Responses;

namespace Service.Services.Interfaces
{
    public interface IAccountService
    {
        Task<SignUpResponse> SignUpAsync(SignUpDto user);
        Task<IEnumerable<UserDto>> GetUsersAsync();
        Task<UserDto> GetUserByIdAsync(string id);
        Task<AppUser> GetUserByUsernameAsync(string username);
        Task DeleteUsersAsync();
        Task DeleteUserByIdAsync(string id);
        Task<SignInResponse> SignInAsync(SignInDto user);
        Task<bool> AddRoleAsync(string userId,string roleId);
        Task<ICollection<RoleDto>> GetRolesAsync();
        Task<EmailConfirmationResponse> SendEmail(string email,string subject);
        Task<EmailConfirmationResponse> EmailConfirm(string userId, string token);



    }
}
