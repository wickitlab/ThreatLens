using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using ThreatLens.Data;
using ThreatLens.Domain;

namespace ThreatLens.Dashboard;

public static class DashboardAuth
{
    public const string SchemeName = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string LoginPath = "/login";
    public const string LogoutPath = "/logout";
    public const string BootstrapAdminEmail = "admin@threatlens.local";

    public static void AddDashboardAuth(this IServiceCollection services)
    {
        services.AddAuthentication(SchemeName)
            .AddCookie(SchemeName, opt =>
            {
                opt.LoginPath = LoginPath;
                opt.LogoutPath = LogoutPath;
                opt.AccessDeniedPath = LoginPath;
                opt.ExpireTimeSpan = TimeSpan.FromHours(8);
                opt.SlidingExpiration = true;
                opt.Cookie.Name = "threatlens.auth";
                opt.Cookie.HttpOnly = true;
                opt.Cookie.SameSite = SameSiteMode.Strict;
                opt.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
        services.AddAuthorization(opt =>
        {
            opt.FallbackPolicy = opt.DefaultPolicy;
        });
        services.AddCascadingAuthenticationState();
    }

    /// Seed the bootstrap admin if no users exist. The password comes from
    /// THREATLENS_ADMIN_PASSWORD only (see BootstrapSecrets), so nothing about
    /// the account is ever written to the log.
    public static async Task SeedBootstrapAdminAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ThreatLensDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

        if (await db.Users.AnyAsync()) return;

        var password = BootstrapSecrets.RequireAdminPassword(
            Environment.GetEnvironmentVariable(BootstrapSecrets.AdminPasswordVariable));

        db.Users.Add(new User
        {
            Email = BootstrapAdminEmail,
            PasswordHash = PasswordHasher.Hash(password),
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        logger.LogWarning("Created the bootstrap dashboard admin from THREATLENS_ADMIN_PASSWORD");
    }

    public static ClaimsPrincipal BuildPrincipal(User user)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Email, user.Email),
            ],
            SchemeName);
        return new ClaimsPrincipal(identity);
    }
}
