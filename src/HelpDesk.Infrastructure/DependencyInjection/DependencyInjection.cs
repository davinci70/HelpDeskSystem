using HelpDesk.Infrastructure.Notifications;
using HelpDesk.Infrastructure.Persistence;

namespace HelpDesk.Infrastructure.DependencyInjection;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IApplicationDbContext>(serviceProvider =>
            serviceProvider.GetRequiredService<ApplicationDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddHttpContextAccessor();

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        services.AddScoped<IPasswordHasher, PasswordHasher>();

        services.AddScoped<IJwtProvider, JwtProvider>();

        services.AddScoped<ICurrentUserService, CurrentUserService>();

        AddNotificationSender(services, configuration);

        return services;
    }

    private static void AddNotificationSender(IServiceCollection services, IConfiguration configuration)
    {
        try
        {
            if (FirebaseApp.DefaultInstance is null)
            {
                FirebaseApp.Create(new AppOptions
                {
                    Credential = GoogleCredential.GetApplicationDefault(),
                    ProjectId = configuration["Firebase:ProjectId"]
                });
            }

            services.AddScoped<INotificationSender, FirebaseNotificationSender>();
        }
        catch (Exception)
        {
            // Without Google credentials the app used to crash at startup. Push
            // notifications are optional, so fall back to a no-op sender instead.
            services.AddScoped<INotificationSender, NullNotificationSender>();
        }
    }
}
