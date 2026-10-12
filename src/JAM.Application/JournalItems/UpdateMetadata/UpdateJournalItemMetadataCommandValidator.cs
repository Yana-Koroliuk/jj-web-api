using FluentValidation;

namespace JAM.Application.JournalItems.UpdateMetadata;

public class UpdateJournalItemMetadataCommandValidator : AbstractValidator<UpdateJournalItemMetadataCommand>
{
    public UpdateJournalItemMetadataCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Mood)
            .GreaterThanOrEqualTo(0).When(x => x.Mood.HasValue)
            .LessThanOrEqualTo(5).When(x => x.Mood.HasValue);

        RuleFor(x => x.TagIds)
            .NotNull();

        RuleForEach(x => x.TagIds!)
            .GreaterThan(0);
    }
}
