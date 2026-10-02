namespace JAM.Application.Abstractions.Exceptions;

[Serializable]
public sealed class QuotasValidationException : Exception
{
    public QuotasValidationException() : base("Quota validation failed.") { }

    public QuotasValidationException(string message) : base(message) { }

    public QuotasValidationException(string message, Exception innerException) : base(message, innerException) { }
}
