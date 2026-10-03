using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Quotas;

namespace JAM.Application.Abstractions.Behaviors;

internal static class QuotasDecorator
{
    internal sealed class CommandBaseHandler<TCommand>(
        ICommandHandler<TCommand> inner,
        IEnumerable<IQuotasValidator<TCommand>> validators)
        : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        public async Task Handle(TCommand command, CancellationToken cancellationToken)
        {
            if (validators.Any())
            {
                var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(command, cancellationToken)));
                var errors = results.SelectMany(r => r).Where(e => !string.IsNullOrWhiteSpace(e)).ToList();

                if (errors.Count > 0)
                {
                    throw new QuotasValidationException(errors.First());
                }
            }

            await inner.Handle(command, cancellationToken);
        }
    }

    internal sealed class CommandHandler<TCommand, TResponse>(
        ICommandHandler<TCommand, TResponse> inner,
        IEnumerable<IQuotasValidator<TCommand>> validators)
        : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        public async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
        {
            if (validators.Any())
            {
                var results = await Task.WhenAll(validators.Select(v => v.ValidateAsync(command, cancellationToken)));
                var errors = results.SelectMany(r => r).Where(e => !string.IsNullOrWhiteSpace(e)).ToList();

                if (errors.Count > 0)
                {
                    throw new QuotasValidationException(errors.First());
                }
            }

            return await inner.Handle(command, cancellationToken);
        }
    }
}
