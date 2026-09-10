namespace JAM.Application.Abstractions.Exceptions;

[Serializable]
public class BadRequestException : Exception
{
    public BadRequestException() : base("The request could not be processed due to invalid input or parameters.") { }

    public BadRequestException(string message) : base(message) { }

    public BadRequestException(string message, Exception innerException) : base(message, innerException) { }
}
