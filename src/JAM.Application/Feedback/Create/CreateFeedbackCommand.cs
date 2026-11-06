using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Feedback;

namespace JAM.Application.Feedback.Create;

public record CreateFeedbackCommand(string Category, string Message) : ICommand<int>;

public class CreateFeedbackCommandHandler(IApplicationDbContext context, IUserContext userContext)
    : ICommandHandler<CreateFeedbackCommand, int>
{
    public async Task<int> Handle(CreateFeedbackCommand request, CancellationToken cancellationToken)
    {
        var feedback = new UserFeedback
        {
            UserId = userContext.UserId,
            Email = userContext.Email,
            Category = Enum.Parse<FeedbackCategory>(request.Category.Trim(), ignoreCase: true),
            Message = request.Message.Trim()
        };

        context.UserFeedbacks.Add(feedback);
        await context.SaveChangesAsync(cancellationToken);

        return feedback.Id;
    }
}
