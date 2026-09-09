using JAM.Application.Abstractions.Messaging;
using Microsoft.Extensions.Logging;

namespace JAM.Application.Abstractions.Behaviors;

internal static class LoggingDecorator
{
    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> inner,
        ILogger<CommandBaseHandler<TCommand>> logger)
        : ICommandHandler<TCommand> where TCommand : ICommand
    {
        public async Task Handle(TCommand command, CancellationToken cancellationToken)
        {
            logger.LogInformation("Processing command {CommandName}", typeof(TCommand).Name);

            await inner.Handle(command, cancellationToken);

            logger.LogInformation("Completed command {CommandName}", typeof(TCommand).Name);
        }
    }

    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> inner,
        ILogger<CommandHandler<TCommand, TResponse>> logger)
        : ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
    {
        public async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
        {
            logger.LogInformation("Processing command {CommandName}", typeof(TCommand).Name);

            var result = await inner.Handle(command, cancellationToken);

            logger.LogInformation("Completed command {CommandName}", typeof(TCommand).Name);

            return result;
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> inner,
        ILogger<QueryHandler<TQuery, TResponse>> logger)
        : IQueryHandler<TQuery, TResponse> where TQuery : IQuery<TResponse>
    {
        public async Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
        {
            logger.LogInformation("Processing query {QueryName}", typeof(TQuery).Name);

            var result = await inner.Handle(query, cancellationToken);

            logger.LogInformation("Completed query {QueryName}", typeof(TQuery).Name);

            return result;
        }
    }
}
