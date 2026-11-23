namespace JAM.Application.Abstractions.Exceptions;

[Serializable]
public class UpstreamDependencyException : Exception
{
    public UpstreamDependencyException()
        : base("An upstream dependency is currently unavailable.")
    {
    }

    public UpstreamDependencyException(string message)
        : base(message)
    {
    }

    public UpstreamDependencyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
