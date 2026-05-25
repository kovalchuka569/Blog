using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Blog.Application.Common.Converters;
using Blog.Application.Configurations;
using Blog.Application.FactoryMethod;
using Blog.Application.Interfaces.FactoryMethod;
using Blog.Application.Interfaces.Providers;
using Blog.Application.Interfaces.Services;
using Blog.Application.Providers;
using Blog.Application.Services;
using Blog.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Blog.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IMomentProvider, MomentProvider>();

        services.AddScoped<IJwtProvider, JwtProvider>();
        services.AddScoped<IGoogleService, GoogleService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<ICommentService, CommentService>();

        services.AddTransient(typeof(IPaginationFactory<>), typeof(PaginationFactory<>));

        // Add JsonSerializerOptions
        var jsonOptions = new JsonSerializerOptions
        {
            Converters = { new ServerResponseStringEnumConverter<ErrorCode>() },
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase
        };

        services.AddSingleton(jsonOptions);

        return services;
    }

    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtConfiguration>(configuration.GetSection(JwtConfiguration.ConfigurationKey));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                var jwtConfig = configuration.GetSection(JwtConfiguration.ConfigurationKey).Get<JwtConfiguration>();

                if (string.IsNullOrWhiteSpace(jwtConfig?.Key))
                    throw new InvalidOperationException("JWT Key is missing in configuration.");

                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,

                    ValidIssuer = jwtConfig.Issuer,
                    ValidAudience = jwtConfig.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfig.Key)),

                    RoleClaimType = ClaimTypes.Role,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy("admin", policy => policy.RequireRole("Admin"))
            .AddPolicy("user", policy => policy.RequireRole("User"));

        return services;
    }
}
