using Microsoft.AspNetCore.Identity;

namespace Envygram_API.Data
{

    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(
            IServiceProvider services)
        {
            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles =
            {
            "User",
            "Moderator",
            "Admin"
        };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(role)
                    );

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(
                            ", ",
                            result.Errors.Select(e => e.Description)
                        );

                        throw new Exception(
                            $"Failed to create role {role}: {errors}"
                        );
                    }
                }
            }
        }
    }

}
