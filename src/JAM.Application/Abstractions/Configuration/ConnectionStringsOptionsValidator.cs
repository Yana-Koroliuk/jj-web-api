using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Configuration;

public sealed class ConnectionStringsOptionsValidator : IValidateOptions<ConnectionStringsOptions>
{
    public ValidateOptionsResult Validate(string? name, ConnectionStringsOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.DefaultConnection))
        {
            errors.Add($"{nameof(ConnectionStringsOptions.DefaultConnection)} is required.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
