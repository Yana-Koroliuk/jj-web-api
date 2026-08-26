using FluentValidation;

namespace JAM.Application.Commands.AiAnalyses.Create;

public class CreateAiAnalysisCommandValidator : AbstractValidator<CreateAiAnalysisCommand>
{
    public CreateAiAnalysisCommandValidator()
    {
        RuleFor(x => x.JournalItemId).GreaterThan(0);

        RuleFor(x => x.AiPersonaId).GreaterThan(0);
    }
}
