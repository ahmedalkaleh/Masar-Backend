using Masar.Application.Features.Identity.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Users;

namespace Masar.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<bool> IsInRoleAsync(string userId, string role);

    Task<bool> AuthorizeAsync(string userId, string? policyName);

    Task<Result<AppUserDto>> AuthenticateAsync(string UserName, string password);

    Task<Result<AppUserDto>> AuthenticateAsync(string UserName, string password, string role);
    Task<Result<AppUserDto>> GetUserByIdAsync(string userId);

    Task<string?> GetUserNameAsync(string userId);
    Task<Result<string>> CreateUserAsync(
     string userId,
     string userName,
     string password,
     string role);
    Task<Result<bool>> UpdatePasswordAsync(string userId, string newPassword);

    Task<Result<bool>> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    Task<Result<bool>> ChangeStatus(string userId, UserStatus status);
    Task<Result<bool>> DeleteUserAsync(string userId);
}