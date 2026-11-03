using FluentValidation;

namespace JAM.Application.ActionItems.Update;

public class UpdateActionItemCommandValidator : AbstractValidator<UpdateActionItemCommand>
{
    public UpdateActionItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Content)
            .NotEmpty()
            .MaximumLength(5000);
    }
}
