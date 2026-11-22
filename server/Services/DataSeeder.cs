using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Server.Data;
using Server.Entitys;

namespace Server.Services
{
    public static class DataSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider, IConfiguration configuration)
        {
            var userManager = serviceProvider.GetRequiredService<UserManager<User_data>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var env = serviceProvider.GetRequiredService<IWebHostEnvironment>();

            string[] roles = { "Admin", "User", "Dealer" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Información del usuario administrador
            var adminEmail = configuration["AdminUser:adminEmail"];
            var adminUserName = configuration["AdminUser:adminUserName"];
            var adminPassword = configuration["AdminUser:Password"];

            var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
            User_data adminUser;

            if (existingAdmin == null)
            {
                adminUser = new User_data
                {
                    UserName = adminUserName,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(adminUser, adminPassword);

                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create admin user: {errors}");
                }
            }
            else
            {
                adminUser = existingAdmin;
            }

            // Asignar el rol Admin si aún no lo tiene
            var rolesForUser = await userManager.GetRolesAsync(adminUser);
            if (!rolesForUser.Contains("Admin"))
            {
                var roleResult = await userManager.AddToRoleAsync(adminUser, Roles.Role_Admin);

                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to assign role to admin: {errors}");
                }
            }

            // Seed SiteSettings
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DbContext_app>();
            if (!await dbContext.SiteSettings.AnyAsync())
            {
                dbContext.SiteSettings.Add(new SiteSettings
                {
                    IsUnderMaintenance = false,
                    MaintenanceMessage = null,
                    MaintenanceStartedAt = null
                });
                await dbContext.SaveChangesAsync();
            }

            if (env.IsDevelopment())
            {
                await SeedDevTestDealerAsync(serviceProvider, configuration, userManager, dbContext);
            }

        }

        private static async Task SeedDevTestDealerAsync(
            IServiceProvider serviceProvider,
            IConfiguration configuration,
            UserManager<User_data> userManager,
            DbContext_app dbContext)
        {
            var devEmail = configuration["DevTestDealer:Email"];
            var devPassword = configuration["DevTestDealer:Password"];
            var devUsername = configuration["DevTestDealer:Username"];
            var dealerName = configuration["DevTestDealer:DealerName"];
            var dealerDomain = configuration["DevTestDealer:DealerDomain"];

            if (string.IsNullOrEmpty(devEmail) || string.IsNullOrEmpty(devPassword))
                return;

            var existingDevDealer = await userManager.FindByEmailAsync(devEmail);
            User_data devDealerUser;

            if (existingDevDealer == null)
            {
                devDealerUser = new User_data
                {
                    UserName = devUsername,
                    Email = devEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(devDealerUser, devPassword);
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to create dev dealer user: {errors}");
                }

                var roleResult = await userManager.AddToRoleAsync(devDealerUser, Roles.Role_Dealer);
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                    throw new Exception($"Failed to assign Dealer role to dev dealer: {errors}");
                }
            }
            else
            {
                devDealerUser = existingDevDealer;
                var roles = await userManager.GetRolesAsync(devDealerUser);
                if (!roles.Contains(Roles.Role_Dealer))
                {
                    await userManager.AddToRoleAsync(devDealerUser, Roles.Role_Dealer);
                }

                // Actualizar password si cambió en la configuración
                var passwordHasher = new PasswordHasher<User_data>();
                var verificationResult = passwordHasher.VerifyHashedPassword(devDealerUser, devDealerUser.PasswordHash!, devPassword);
                if (verificationResult == PasswordVerificationResult.Failed)
                {
                    var removeResult = await userManager.RemovePasswordAsync(devDealerUser);
                    if (removeResult.Succeeded)
                    {
                        await userManager.AddPasswordAsync(devDealerUser, devPassword);
                    }
                }
            }

            if (!await dbContext.Dealers.AnyAsync(d => d.OwnerId == devDealerUser.Id))
            {
                // Generar API key para el dealer de desarrollo
                var rawApiKey = $"dk_{(dealerDomain ?? "testdealer.local").Replace(".", "_")}_{Guid.NewGuid():N}";
                var apiKeyHash = Server.Helpers.ApiKeyHelper.HashApiKey(rawApiKey);

                dbContext.Dealers.Add(new Dealer
                {
                    Id = Guid.NewGuid(),
                    Name = dealerName ?? "Test Dealer Dev",
                    Domain = dealerDomain ?? "testdealer.local",
                    OwnerEmail = devEmail,
                    OwnerId = devDealerUser.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true,
                    ApiKey = rawApiKey,
                    ApiKeyHash = apiKeyHash
                });
                await dbContext.SaveChangesAsync();

                // Imprimir la API key en consola para desarrollo
                Console.WriteLine("========================================");
                Console.WriteLine("DEV DEALER API KEY GENERATED:");
                Console.WriteLine($"Domain: {dealerDomain ?? "testdealer.local"}");
                Console.WriteLine($"API Key: {rawApiKey}");
                Console.WriteLine("Add this to your frontend .env file:");
                Console.WriteLine($"VITE_DEALER_API_KEY={rawApiKey}");
                Console.WriteLine("========================================");
            }
            else
            {
                // Verificar si el dealer existente tiene ApiKey, si no, generar uno
                var existingDealer = await dbContext.Dealers.FirstOrDefaultAsync(d => d.OwnerId == devDealerUser.Id);
                if (existingDealer != null && (string.IsNullOrEmpty(existingDealer.ApiKey) || string.IsNullOrEmpty(existingDealer.ApiKeyHash)))
                {
                    var rawApiKey = $"dk_{existingDealer.Domain.Replace(".", "_")}_{Guid.NewGuid():N}";
                    existingDealer.ApiKey = rawApiKey;
                    existingDealer.ApiKeyHash = Server.Helpers.ApiKeyHelper.HashApiKey(rawApiKey);
                    await dbContext.SaveChangesAsync();

                    Console.WriteLine("========================================");
                    Console.WriteLine("DEV DEALER API KEY GENERATED (was missing):");
                    Console.WriteLine($"Domain: {existingDealer.Domain}");
                    Console.WriteLine($"API Key: {rawApiKey}");
                    Console.WriteLine("Add this to your frontend .env file:");
                    Console.WriteLine($"VITE_DEALER_API_KEY={rawApiKey}");
                    Console.WriteLine("========================================");
                }
            }
        }
    }
}
