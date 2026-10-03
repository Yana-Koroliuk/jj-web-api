using JAM.Application.Abstractions.Messaging;

namespace JAM.Application.Abstractions.Quotas;

public interface IQuotasValidator<in TCommand> where TCommand : IBaseCommand
{
    Task<IReadOnlyList<string>> ValidateAsync(TCommand command, CancellationToken cancellationToken);
}
