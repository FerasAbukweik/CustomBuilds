using CustomBuilds.Application.Contracts.Identity;
using CustomBuilds.Infrastructure.ExtensionMethods;
using System.Text;
using CustomBuilds.Security.Options;
using CustomBuilds.Security.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CustomBuilds.Security.ExtensionMethods;

internal static class SecurityServicesExtensionMethods
{
    internal static IServiceCollection AddSecurityDatabase(
        this IServiceCollection services,
        IConfiguration config)
    {
        return services.AddDbContext<ApplicationSecurityDbContext>(options => options.UseStoreDatabase(config));
    }

    internal static IServiceCollection AddAccountIdentity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIdentityCore<StoreUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireNonAlphanumeric = false;
        })
            .AddRoles<StoreRole>()
            .AddEntityFrameworkStores<ApplicationSecurityDbContext>()
            .AddSignInManager();

        return services.Configure<IdentityOptions>(options =>
            configuration.GetSection("Identity:Lockout").Bind(options.Lockout));
    }

    internal static IServiceCollection AddAccountServices(this IServiceCollection services)
    {
        return services.AddScoped<IAccessTokenService, AccessTokenService>()
            .AddScoped<IRefreshTokenService, RefreshTokenService>()
            .AddScoped<ITokensService, TokensService>()
            .AddScoped<IUsersService, UsersService>()
            .AddScoped<IAuthService, AuthService>();
    }

    internal static IServiceCollection AddTokenAuthentication(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.Configure<TokenSettings>(config.GetSection(TokenSettings.SectionName));

        services.AddOptions<TokenSettings>()
            .Validate(options => !string.IsNullOrWhiteSpace(options.Key) && Encoding.UTF8.GetByteCount(options.Key) >= 32,
                "Configure Jwt:Key with a signing key of at least 32 bytes.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer)
                && !string.IsNullOrWhiteSpace(options.Audience), "Jwt issuer and audience are required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.AccessCookie)
                && !string.IsNullOrWhiteSpace(options.RefreshCookie)
                && !string.Equals(options.AccessCookie, options.RefreshCookie, StringComparison.OrdinalIgnoreCase),
                "Jwt access and refresh cookie names must be present and distinct.")
            .Validate(options => options.AccessTokenMinutes > 0 && options.RefreshTokenDays > 0
                && options.ClockSkewSeconds >= 0, "Jwt token lifetimes must be positive and clock skew cannot be negative.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<TokenSettings>>((options, configuredTokens) =>
            {
                var tokens = configuredTokens.Value;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = tokens.Issuer,
                    ValidAudience = tokens.Audience,
                    IssuerSigningKey = tokens.CreateSigningKey(),
                    ClockSkew = TimeSpan.FromSeconds(tokens.ClockSkewSeconds)
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var cookies = context.HttpContext.RequestServices.GetRequiredService<ICookieService>();
                        context.Token = cookies.Read(tokens.AccessCookie);
                        return Task.CompletedTask;
                    }
                };
            });

        return services;
    }
}
