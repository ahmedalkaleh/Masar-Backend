using Microsoft.AspNetCore.Identity;

namespace Masar.Infrastructure.Identity;

public static class IdentityRoleSeeder
{
    private static readonly string[] Roles = ["Admin", "Passenger", "Staff"];

    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in Roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }
}