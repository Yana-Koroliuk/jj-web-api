using FluentValidation;
using JAM.Application.Abstractions.Messaging;

namespace JAM.Application.Abstractions.Behaviors;

internal static class ValidationDecorator
{
    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> inner,
        IEnumerable<IValidator<TCommand>> validators)
        : ICommandHandler<TCommand> where TCommand : ICommand
    {
        public async Task Handle(TCommand command, CancellationToken cancellationToken)
        {
            var context = new ValidationContext<TCommand>(command);

            var validationFailures = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context)));

            var errors = validationFailures
                    .Where(r => r.Errors.Count > 0)
                    .SelectMany(r => r.Errors)
                    .Where(f => f != null)
                    .ToList();

            if (errors.Count > 0)
            {
                throw new ValidationException(errors);
            }

            await inner.Handle(command, cancellationToken);
        }
    }

    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> inner,
        IEnumerable<IValidator<TCommand>> validators)
        : ICommandHandler<TCommand, TResponse> where TCommand : ICommand<TResponse>
    {
        public async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
        {
            var context = new ValidationContext<TCommand>(command);

            var validationFailures = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context)));

            var errors = validationFailures
                    .Where(r => r.Errors.Count > 0)
                    .SelectMany(r => r.Errors)
                    .Where(f => f != null)
                    .ToList();

            if (errors.Count > 0)
            {
                throw new ValidationException(errors);
            }

            return await inner.Handle(command, cancellationToken);
        }
    }

    internal sealed class QueryHandler<TQuery, TResponse>(
        IQueryHandler<TQuery, TResponse> inner,
        IEnumerable<IValidator<TQuery>> validators)
        : IQueryHandler<TQuery, TResponse> where TQuery : IQuery<TResponse>
    {
        public async Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
        {
            var context = new ValidationContext<TQuery>(query);

            var validationFailures = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context)));

            var errors = validationFailures
                .Where(r => r.Errors.Count > 0)
                .SelectMany(r => r.Errors)
                .Where(f => f != null)
                .ToList();

            if (errors.Count > 0)
            {
                throw new ValidationException(errors);
            }

            return await inner.Handle(query, cancellationToken);
        }
    }
}
