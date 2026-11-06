using FluentValidation;

namespace JAM.Application.ActionItems.SetCompletion;

public class SetActionItemCompletionCommandValidator : AbstractValidator<SetActionItemCompletionCommand>
{
    public SetActionItemCompletionCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        
        RuleFor(x => x.IsCompleted).NotNull();
    }
}
