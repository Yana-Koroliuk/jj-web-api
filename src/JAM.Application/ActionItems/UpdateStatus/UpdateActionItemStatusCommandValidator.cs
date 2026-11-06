using FluentValidation;

namespace JAM.Application.ActionItems.UpdateStatus;

public class UpdateActionItemStatusCommandValidator : AbstractValidator<UpdateActionItemStatusCommand>
{
    public UpdateActionItemStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
