using JAM.Domain.Abstractions;

namespace JAM.Domain.Feedback;

public class UserFeedback : AuditableEntity
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public FeedbackCategory Category { get; set; } = FeedbackCategory.General;
    public string Message { get; set; } = string.Empty;
}
