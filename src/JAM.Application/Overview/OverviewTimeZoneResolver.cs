using JAM.Application.Abstractions.Exceptions;

namespace JAM.Application.Overview;

internal static class OverviewTimeZoneResolver
{
    internal const string InvalidTimezoneMessage = "Timezone must be a valid IANA timezone identifier.";

    internal static bool TryResolve(string? value)
    {
        try
        {
            _ = ResolveOrUtc(value);
            return true;
        }
        catch (BadRequestException)
        {
            return false;
        }
    }

    internal static TimeZoneInfo ResolveOrUtc(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(value.Trim());
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new BadRequestException(InvalidTimezoneMessage, ex);
        }
        catch (InvalidTimeZoneException ex)
        {
            throw new BadRequestException(InvalidTimezoneMessage, ex);
        }
    }
}
