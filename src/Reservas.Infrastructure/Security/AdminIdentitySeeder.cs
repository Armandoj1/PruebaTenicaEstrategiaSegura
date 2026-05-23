using Microsoft.AspNetCore.Identity;
using Reservas.Domain.Auth;

namespace Reservas.Infrastructure.Security;

public class AdminIdentitySeeder(
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager)
{
    public const string AdminRole = "Administrador";
    public const string AdminDocument = "123456789";
    public const string AdminPassword = "123456";

    public async Task SeedAsync()
    {
        if (!await roleManager.RoleExistsAsync(AdminRole))
        {
            var roleResult = await roleManager.CreateAsync(new IdentityRole(AdminRole));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"No fue posible crear el rol {AdminRole}.");
            }
        }

        var user = await userManager.FindByNameAsync(AdminDocument);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = AdminDocument,
                NumeroDocumento = AdminDocument,
                NombreCompleto = "Administrador FODUN",
                Email = "admin@fodun.local",
                EmailConfirmed = true,
                IsAccountActivated = true
            };

            var createResult = await userManager.CreateAsync(user, AdminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(x => x.Description));
                throw new InvalidOperationException($"No fue posible crear el usuario administrador: {errors}");
            }
        }
        else
        {
            var changed = false;

            if (!user.IsAccountActivated)
            {
                user.IsAccountActivated = true;
                changed = true;
            }

            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(user.NumeroDocumento))
            {
                user.NumeroDocumento = AdminDocument;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(user.NombreCompleto))
            {
                user.NombreCompleto = "Administrador FODUN";
                changed = true;
            }

            if (changed)
            {
                var updateResult = await userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    var errors = string.Join("; ", updateResult.Errors.Select(x => x.Description));
                    throw new InvalidOperationException($"No fue posible actualizar el usuario administrador: {errors}");
                }
            }
        }

        if (!await userManager.IsInRoleAsync(user, AdminRole))
        {
            var addRoleResult = await userManager.AddToRoleAsync(user, AdminRole);
            if (!addRoleResult.Succeeded)
            {
                var errors = string.Join("; ", addRoleResult.Errors.Select(x => x.Description));
                throw new InvalidOperationException($"No fue posible asignar el rol administrador: {errors}");
            }
        }
    }
}
