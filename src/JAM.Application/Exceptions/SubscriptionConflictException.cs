namespace JAM.Application.Exceptions;

[Serializable]
public class SubscriptionConflictException(string message) : Exception(message)
{

}
