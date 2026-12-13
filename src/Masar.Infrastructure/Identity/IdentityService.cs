using Masar.Application.Common.Interfaces;
using Masar.Application.Features.Identity.Dtos;
using Masar.Domain.Common.Results;
using Masar.Domain.Identity;
using Masar.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System;
using System.Data;
using System.Linq;
using System.Threading.Tasks;

namespace Masar.Infrastructure.Identity;

public class IdentityService(
    UserManager<AppUser> userManager,
    IUserClaimsPrincipalFactory<AppUser> userClaimsPrincipalFactory,
    IAuthorizationService authorizationService,
    RoleManager<IdentityRole> roleManager) : IIdentityService
{
    private readonly UserManager<AppUser> _userManager = userManager;
    private readonly IUserClaimsPrincipalFactory<AppUser> _userClaimsPrincipalFactory = userClaimsPrincipalFactory;
    private readonly IAuthorizationService _authorizationService = authorizationService;
    private readonly RoleManager<IdentityRole> _roleManager = roleManager;

    public async Task<bool> IsInRoleAsync(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user != null && await _userManager.IsInRoleAsync(user, role);
    }

    public async Task<bool> AuthorizeAsync(string userId, string? policyName)
    {
        if (string.IsNullOrWhiteSpace(policyName))
        {
            return false; 
        }
        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return false;
        }

        var principal = await _userClaimsPrincipalFactory.CreateAsync(user);

        var result = await _authorizationService.AuthorizeAsync(principal, policyName!);

        return result.Succeeded;
    }

    public async Task<Result<AppUserDto>> AuthenticateAsync(string userName, string password)
    {
        // 1. البحث باستخدام اسم المستخدم بدلاً من الإيميل
        var user = await _userManager.FindByNameAsync(userName);
        
        if (user is null)
        {
            return Error.NotFound("User_Not_Found", $"User with username '{userName}' not found");
        }

        // 2. التحقق من كلمة المرور
        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            return Error.Conflict("Invalid_Login_Attempt", "Username / Password are incorrect");
        }

        // 3. التحقق من فعالية الحساب
        if(user.Status == Domain.Users.UserStatus.Inactive)
        {
            return Error.Forbidden("User_Inactive", "Your account is inactive. Please contact the administrator to activate your account.");
        }

        // 4. إرجاع الـ Dto مع الـ Roles والـ Claims
        return new AppUserDto(
            user.Id,
            user.UserName!,
            await _userManager.GetRolesAsync(user),
            await _userManager.GetClaimsAsync(user));
    }

    public async Task<Result<AppUserDto>> AuthenticateAsync(
        string userName,
        string password,
        string role)
    {
        // 1. Find user by username.
        var user = await _userManager.FindByNameAsync(userName);

        if (user is null)
        {
            return Error.Unauthorized(
                "Invalid_Credentials",
                "Username or password is incorrect.");
        }

        // 2. Verify password.
        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            return Error.Unauthorized(
                "Invalid_Credentials",
                "Username or password is incorrect.");
        }

        // 3. Check account status.
        if (user.Status == Domain.Users.UserStatus.Inactive)
        {
            return Error.Forbidden(
                "User_Inactive",
                "Your account is inactive. Please contact the administrator to activate your account.");
        }

        // 4. Verify requested role.
        if (!await _userManager.IsInRoleAsync(user, role))
        {
            return Error.Forbidden(
                "Role_Mismatch",
                "You are not authorized to access this application.");
        }

        // 5. Return authenticated user information.
        return new AppUserDto(
            user.Id,
            user.UserName!,
            await _userManager.GetRolesAsync(user),
            await _userManager.GetClaimsAsync(user));
    }

    public async Task<Result<AppUserDto>> GetUserByIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Error.NotFound("User_Not_Found", $"User with ID '{userId}' not found.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        var claims = await _userManager.GetClaimsAsync(user);

        return new AppUserDto(user.Id, user.UserName!, roles, claims);
    }

    public async Task<string?> GetUserNameAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);

        return user?.UserName;
    }

    public async Task<Result<string>> CreateUserAsync(string userId, string userName, string password, string role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return Error.Validation("Identity_Role_Required", "User role is required.");
        }

        if (!await _roleManager.RoleExistsAsync(role))
        {
            return Error.NotFound("Identity_Role_Not_Found", $"Role '{role}' does not exist.");
        }

        var appUser = new AppUser
        {
            Id = userId,
            UserName = userName,
            Email = $"{userName.ToLower()}@masar.local",
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(appUser, password);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return Error.Conflict("Identity_Create_Failed", errors);
        }

        var roleResult = await _userManager.AddToRoleAsync(appUser, role);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(appUser);
            var roleErrors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
            return Error.Conflict("Identity_Add_Role_Failed", roleErrors);
        }

        return appUser.Id;
    }

    public async Task<Result<bool>> UpdatePasswordAsync(string userId, string newPassword)
    {
        var appUser = await _userManager.FindByIdAsync(userId);
        if (appUser is null)
        {
            return Error.NotFound("Identity_User_NotFound", "Identity user not found.");
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(appUser);
        var result = await _userManager.ResetPasswordAsync(appUser, token, newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return Error.Conflict("Identity_Password_Update_Failed", errors);
        }

        return true;
    }


    public async Task<Result<bool>> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword)
    {
        var appUser = await _userManager.FindByIdAsync(userId);

        if (appUser is null)
        {
            return Error.NotFound(
                "Identity_User_NotFound",
                "Identity user not found.");
        }

        var result = await _userManager.ChangePasswordAsync(
            appUser,
            currentPassword,
            newPassword);

        if (!result.Succeeded)
        {
            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            return Error.Conflict(
                "Identity_Password_Update_Failed",
                errors);
        }

        return true;
    }


    public async Task<Result<bool>> ChangeStatus(string userId, UserStatus status)
    {
        var appUser = await _userManager.FindByIdAsync(userId);
        if (appUser is null)
        {
            return Error.NotFound("Identity_User_NotFound", "Identity user not found.");
        }

        appUser.Status = status;

        var result = await _userManager.UpdateAsync(appUser);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            return Error.Conflict("Identity_Change_Status_Failed", errors);
        }


        return true;
    }

    public async Task<Result<bool>> DeleteUserAsync(string userId)
    {
        var appUser = await _userManager.FindByIdAsync(userId);
        if (appUser is null)
        {
            return Error.NotFound("Identity_User_NotFound", "Identity user not found.");
        }

        var result = await _userManager.DeleteAsync(appUser);

        if (!result.Succeeded)
        {
            return Error.Failure("Identity_Delete_Failed", "Could not remove identity user.");
        }

        return true;
    }
}