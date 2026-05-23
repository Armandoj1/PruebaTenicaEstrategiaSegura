using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Reservas.Application.Contracts;
using Reservas.Infrastructure.Options;
using Reservas.Infrastructure.Security;
using Reservas.Infrastructure.Services;

namespace Reservas.Infrastructure.DependencyInjection;

public static class InfrastructureServices
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddScoped<IReservaQueryService, ReservaQueryService>();
        services.AddScoped<IAuthWorkflowService, AuthWorkflowService>();
        services.AddScoped<IReservaPortalService, ReservaPortalService>();
        services.AddScoped<IPerfilService, ProfileService>();
        services.AddScoped<IHomeService, HomeService>();
        services.AddScoped<IAdminCatalogService, AdminCatalogService>();
        services.AddScoped<AdminIdentitySeeder>();
        services.AddScoped<MockPaymentService>();
        services.AddScoped<WompiPaymentService>();
        services.AddScoped<IPaymentService>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<WompiOptions>>().Value;
            return options.Enabled
                ? sp.GetRequiredService<WompiPaymentService>()
                : sp.GetRequiredService<MockPaymentService>();
        });
        return services;
    }
}
