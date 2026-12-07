using Matchmaking.Domain.Constants;
using Matchmaking.Domain.Entities;
using Matchmaking.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Matchmaking.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        string? adminUsername,
        string? adminEmail,
        string? adminPassword)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<AppDbContext>();

        // Create any role that does not exist yet
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
        }

        // Without admin credentials in configuration we only seed the roles
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            return;

        if (await userManager.FindByEmailAsync(adminEmail) is not null)
            return;

        var username = string.IsNullOrWhiteSpace(adminUsername) ? "admin" : adminUsername;
        var admin = new ApplicationUser { UserName = username, Email = adminEmail };

        await using var transaction = await db.Database.BeginTransactionAsync();

        var result = await userManager.CreateAsync(admin, adminPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not create the admin user: {errors}");
        }

        await userManager.AddToRolesAsync(admin, [Roles.Admin, Roles.Player]);

        db.Players.Add(new Player { Id = admin.Id, Username = username, Email = adminEmail });
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }
}