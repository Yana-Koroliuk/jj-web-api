using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace JAM.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var executingAssembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(executingAssembly);
        });

        return services;
    }
}
