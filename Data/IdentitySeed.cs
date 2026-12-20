using Microsoft.AspNetCore.Identity;
using tp_git.Models;

namespace tp_git.Data;

public static class IdentitySeed
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(IdentitySeed));

        foreach (var roleName in new[] { "Admin", "Customer" })
        {
            if (await roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Impossible de créer le rôle {roleName}: {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }

        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Admin bootstrap credentials are not configured. Set SeedAdmin:Email and SeedAdmin:Password in User Secrets to seed the administrator.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Configurez ensemble SeedAdmin:Email et SeedAdmin:Password dans User Secrets.");

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = "Admin"
            };
            var createResult = await userManager.CreateAsync(admin, password);
            if (!createResult.Succeeded)
                throw new InvalidOperationException(
                    $"Impossible de créer le compte administrateur: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException(
                    $"Impossible d'attribuer le rôle Admin: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}
