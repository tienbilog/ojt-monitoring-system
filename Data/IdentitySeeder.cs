using Microsoft.AspNetCore.Identity;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Data;

public static class IdentitySeeder
{
    // Seeds the three roles and one Coordinator account.
    // Email/password come from configuration (user-secrets), never from code:
    //   Seed:CoordinatorEmail, Seed:CoordinatorPassword
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        foreach (var role in Roles.All)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var email = config["Seed:CoordinatorEmail"];
        var password = config["Seed:CoordinatorPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        if (await userManager.FindByEmailAsync(email) is null)
        {
            var coordinator = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "School Coordinator",
                IsActive = true,
                MustChangePassword = true
            };
            var result = await userManager.CreateAsync(coordinator, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(coordinator, Roles.Coordinator);
        }
    }
}
