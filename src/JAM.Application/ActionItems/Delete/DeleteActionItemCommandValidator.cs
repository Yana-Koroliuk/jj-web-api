using FluentValidation;

namespace JAM.Application.ActionItems.Delete;

public class DeleteActionItemCommandValidator : AbstractValidator<DeleteActionItemCommand>
{
    public DeleteActionItemCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
