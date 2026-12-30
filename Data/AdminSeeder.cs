using Envygram_API.models;
using Microsoft.AspNetCore.Identity;

namespace Envygram_API.Data
{
    public static class AdminSeeder
    {
        public static async Task SeedAdminAsync(
            IServiceProvider services,
            IConfiguration configuration)
        {
            var adminEmail = configuration["Admin:Email"];

            // No configured email means no admin promotion is attempted.
            if (string.IsNullOrWhiteSpace(adminEmail))
                return;

            var userManager = services
                .GetRequiredService<UserManager<User>>();

            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            // Make sure the Admin role exists.
            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                throw new InvalidOperationException(
                    "Admin role does not exist. Run RoleSeeder first."
                );
            }

            // Find the existing account.
            var user = await userManager.FindByEmailAsync(adminEmail);

            if (user == null)
            {
                throw new InvalidOperationException(
                    $"No registered user was found with email: {adminEmail}"
                );
            }

            // Avoid assigning the same role repeatedly.
            if (await userManager.IsInRoleAsync(user, "Admin"))
                return;

            // Promote the user to Admin.
            var result = await userManager.AddToRoleAsync(
                user,
                "Admin"
            );

            if (!result.Succeeded)
            {
                var errors = string.Join(
                    ", ",
                    result.Errors.Select(e => e.Description)
                );

                throw new InvalidOperationException(
                    $"Failed to assign Admin role: {errors}"
                );
            }
        }
    }
}
