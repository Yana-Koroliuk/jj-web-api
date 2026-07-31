using FluentValidation;
using MediatR;

namespace JAM.Application.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);

        var validationFailures = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context)));

        var errors = validationFailures
                .Where(r => r.Errors.Count > 0)
                .SelectMany(r => r.Errors)
                .ToList();

        if (errors.Count > 0)
        {
            throw new ValidationException(errors);
        }

        var response = await next();

        return response;
    }
}
