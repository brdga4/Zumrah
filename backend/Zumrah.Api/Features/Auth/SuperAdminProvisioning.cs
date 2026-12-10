using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Zumrah.Api.Data;
using AdminModel = Zumrah.Api.Models.Admin;

namespace Zumrah.Api.Features.Auth;

internal static class SuperAdminProvisioning
{
    internal const string Command = "--provision-super-admin";

    internal static async Task RunAsync(WebApplication app)
    {
        var username = app.Configuration["Bootstrap:Username"]?.Trim();
        var email = app.Configuration["Bootstrap:Email"]?.Trim().ToLowerInvariant();
        var password = app.Configuration["Bootstrap:Password"];
        if (string.IsNullOrWhiteSpace(username) || username.Length > 100 || username.Contains('@') ||
            string.IsNullOrWhiteSpace(email) || email.Length > 255 ||
            !System.Net.Mail.MailAddress.TryCreate(email, out var address) || address.Address != email ||
            password is null || password.Length is < 16 or > 100)
        {
            throw new InvalidOperationException("Set a bootstrap username, email and a password of 16–100 characters.");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ZumrahDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminModel>>();

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Admins.AnyAsync(admin => admin.IsSuperAdmin))
            throw new InvalidOperationException("A platform administrator already exists.");

        var admin = new AdminModel
        {
            AdminId = Guid.NewGuid(),
            IsSuperAdmin = true,
            Username = username,
            Email = email,
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);

        db.Admins.Add(admin);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        app.Logger.LogInformation("Platform administrator provisioned.");
    }
}
