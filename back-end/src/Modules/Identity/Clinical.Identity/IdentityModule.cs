using Clinical.Identity.Authentication;
using Clinical.Identity.Authorization;
using Clinical.Identity.Contracts;
using Clinical.Identity.Persistence;
using Clinical.Identity.Recovery;
using Clinical.SharedKernel.Modules;
using Clinical.SharedKernel.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Clinical.Identity;

/// <summary>IAM module.</summary>
public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddSingleton(new ModuleDescriptor("IAM", IsSpecialty: false));
        services.AddModuleDbContext<IdentityDbContext>(IdentityDbContext.SchemaName);
        services.AddIdentityAccounts();

        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section);
        services.AddHttpContextAccessor();
        services.AddScoped<AccessTokenIssuer>();
        services.AddScoped<RefreshTokenStore>();
        services.AddScoped<SessionService>();
        services.AddScoped<PasswordResetService>();
        services.AddSingleton<PasswordResetQueue>();
        services.AddSingleton<PasswordResetThrottle>();
        services.AddHostedService<PasswordResetWorker>();
        services.AddScoped<IUserAccess, UserAccess>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IMembershipDirectory, MembershipDirectory>();
        services.AddScoped<IAccountDirectory, AccountDirectory>();
        services.AddScoped<IProfessionalRegistryGate, ProfessionalRegistryGate>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>((bearer, jwt, clock) =>
            {
                // Read lazily so tools that only build the host (OpenAPI export) do not need the key.
                bearer.MapInboundClaims = false;
                bearer.TimeProvider = clock;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Value.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Value.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = AccessTokenIssuer.KeyFrom(jwt.Value),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = TokenClaims.Subject,
                    LifetimeValidator = (notBefore, expires, _, parameters) =>
                    {
                        var now = clock.GetUtcNow().UtcDateTime;
                        return expires is not null
                            && (notBefore is null || notBefore.Value - parameters.ClockSkew <= now)
                            && expires.Value + parameters.ClockSkew >= now;
                    },
                };
            });

        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddScoped<IAuthorizationMiddlewareResultHandler, AccessDeniedResultHandler>();
        return services;
    }

    /// <summary>Identity account services (users, password rules, lockout) on top of the module context. Shared with the dev seed.</summary>
    public static IServiceCollection AddIdentityAccounts(this IServiceCollection services)
    {
        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<IdentityDbContext>();
        return services;
    }
}
