using Identity.Application.Abstractions;
using Identity.Infrastructure.Security;
using Identity.Infrastructure.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.Configure<List<UserOptions>>(configuration.GetSection("Users"));

        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IUserRepository, ConfigurationUserRepository>();
        services.AddSingleton<ITokenService, JwtTokenService>();

        return services;
    }
}
