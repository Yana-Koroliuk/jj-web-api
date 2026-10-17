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
            foreach (var validator in validators)
            {
                var errors = await validator.ValidateAsync(command, cancellationToken);
                var firstError = errors.FirstOrDefault(error => !string.IsNullOrWhiteSpace(error));

                if (firstError is not null)
                {
                    throw new QuotasValidationException(firstError);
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
            foreach (var validator in validators)
            {
                var errors = await validator.ValidateAsync(command, cancellationToken);
                var firstError = errors.FirstOrDefault(error => !string.IsNullOrWhiteSpace(error));

                if (firstError is not null)
                {
                    throw new QuotasValidationException(firstError);
                }
            }

            return await inner.Handle(command, cancellationToken);
        }
    }
}
