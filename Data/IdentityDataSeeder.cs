using JanmaSewa.Models;
using Microsoft.AspNetCore.Identity;

namespace JanmaSewa.Data;

public static class IdentityDataSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create the {roleName} role: {string.Join("; ", result.Errors.Select(error => error.Description))}");
                }
            }
        }

        if (!environment.IsDevelopment())
        {
            return;
        }

        var adminEmail = configuration["SeedAdmin:Email"];
        var adminPassword = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "Development administrator seeding requires both SeedAdmin:Email and SeedAdmin:Password.");
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                FullName = "Development Administrator",
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not create the development administrator: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
            }
        }

        var existingRoles = await userManager.GetRolesAsync(admin);
        var otherRoles = existingRoles
            .Where(role => role != RoleNames.Administrator)
            .ToArray();
        if (otherRoles.Length > 0)
        {
            var removeResult = await userManager.RemoveFromRolesAsync(admin, otherRoles);
            if (!removeResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not update the development administrator roles: {string.Join("; ", removeResult.Errors.Select(error => error.Description))}");
            }
        }

        if (!existingRoles.Contains(RoleNames.Administrator))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, RoleNames.Administrator);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not assign the development administrator role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }
    }
}
