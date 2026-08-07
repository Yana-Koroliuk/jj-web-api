using FluentValidation;
using JAM.Application.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace JAM.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var executingAssembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(executingAssembly);

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(executingAssembly);

            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(executingAssembly);

        return services;
    }
}
