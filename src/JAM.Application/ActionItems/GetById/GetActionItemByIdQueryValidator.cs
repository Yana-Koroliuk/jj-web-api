using FluentValidation;

namespace JAM.Application.ActionItems.GetById;

public class GetActionItemByIdQueryValidator : AbstractValidator<GetActionItemByIdQuery>
{
    public GetActionItemByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
    }
}
