using FluentValidation;
using JAM.Application.AiAnalyses.Create;
using JAM.Application.Abstractions.Behaviors;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Quotas;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace JAM.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var executingAssembly = Assembly.GetExecutingAssembly();

        services.Scan(scan => scan
            .FromAssemblies(executingAssembly)
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.Scan(scan => scan
            .FromAssemblies(executingAssembly)
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<>)), publicOnly: false)
                .AsImplementedInterfaces()
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
            .WithScopedLifetime());

        services.Scan(scan => scan
            .FromAssemblies(executingAssembly)
            .AddClasses(classes => classes.AssignableTo(typeof(IQuotasValidator<>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        services.AddScoped<IUserQuotaSnapshotService, UserQuotaSnapshotService>();
        services.AddScoped<IAiAnalysisPromptBuilder, AiAnalysisPromptBuilder>();
        services.AddScoped<IAiAnalysisFallbackFactory, AiAnalysisFallbackFactory>();
        services.AddScoped<IAiAnalysisResultJsonSerializer, AiAnalysisResultJsonSerializer>();
        services.AddScoped<IAiAnalysisGenerationService, AiAnalysisGenerationService>();

        services.Decorate(typeof(ICommandHandler<,>), typeof(QuotasDecorator.CommandHandler<,>));
        services.Decorate(typeof(ICommandHandler<>), typeof(QuotasDecorator.CommandBaseHandler<>));

        services.Decorate(typeof(IQueryHandler<,>), typeof(ValidationDecorator.QueryHandler<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(ValidationDecorator.CommandHandler<,>));
        services.Decorate(typeof(ICommandHandler<>), typeof(ValidationDecorator.CommandBaseHandler<>));

        services.Decorate(typeof(IQueryHandler<,>), typeof(LoggingDecorator.QueryHandler<,>));
        services.Decorate(typeof(ICommandHandler<,>), typeof(LoggingDecorator.CommandHandler<,>));
        services.Decorate(typeof(ICommandHandler<>), typeof(LoggingDecorator.CommandBaseHandler<>));

        services.AddValidatorsFromAssembly(executingAssembly);

        return services;
    }
}
