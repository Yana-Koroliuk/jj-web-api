using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.JournalItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using System.Text;

namespace JAM.Application.AiAnalyses.Create;

public record CreateAiAnalysisCommand(int JournalItemId, int AiPersonaId, bool IsFavorite) : ICommand<int>;

public class CreateAiAnalysisCommandHandler(IApplicationDbContext context, IChatClient aiChatClient, IUserContext userContext) : ICommandHandler<CreateAiAnalysisCommand, int>
{
    public async Task<int> Handle(CreateAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems.Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.JournalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(journalItem.ContentPlain))
        {
            throw new ValidationException($"JournalItem with ID '{request.JournalItemId}' has an empty content.");
        }

        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.AiPersonaId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.AiPersonaId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Name))
        {
            throw new ValidationException($"AiPersona with ID '{request.AiPersonaId}' has an empty name.");
        }

        if (string.IsNullOrWhiteSpace(aiPersona.Description))
        {
            throw new ValidationException($"AiPersona with ID '{request.AiPersonaId}' has an empty description.");
        }

        List<ChatMessage> chatHistory = [
             new ChatMessage(ChatRole.System, GetSystemPrompt()),
             new ChatMessage(ChatRole.User, BuildUserPrompt(journalItem, aiPersona))
        ];

        var sb = new StringBuilder();

        await foreach (var update in aiChatClient.GetStreamingResponseAsync(chatHistory, cancellationToken: cancellationToken))
        {
            sb.Append(update.Text);
        }

        var aiAnalysis = new AiAnalysis
        {
            JournalItemId = request.JournalItemId,
            AiPersonaId = request.AiPersonaId,
            UserId = userContext.UserId,
            Insights = sb.ToString(),
            Snapshot = journalItem.ContentPlain,
            IsFavorite = request.IsFavorite,
        };

        context.AiAnalyses.Add(aiAnalysis);
        context.AiAnalysisQuotaUsages.Add(new AiAnalysisQuotaUsage
        {
            UserId = userContext.UserId
        });
        await context.SaveChangesAsync(cancellationToken);

        return aiAnalysis.Id;
    }

    private static string BuildUserPrompt(JournalItem item, AiPersona persona)
    {
        var builder = new StringBuilder();

        builder.AppendLine("---");
        builder.AppendLine(item.ContentPlain);
        builder.AppendLine("---");
        builder.AppendLine($"Analyze the above journal entry from the perspective of the below persona.");
        builder.AppendLine($"Persona:");

        if (!string.IsNullOrEmpty(persona.Name))
        {
            builder.AppendLine($"- Name: {persona.Name}");
        }

        if (!string.IsNullOrEmpty(persona.Description))
        {
            builder.AppendLine($"- Description: {persona.Description}");
        }

        if (!string.IsNullOrEmpty(persona.Characteristics))
        {
            builder.AppendLine($" - Characteristics: {persona.Characteristics}");
        }

        return builder.ToString();
    }

    private static string GetSystemPrompt()
    {
        return """
            You are “ReflectCoach” — an intelligent adviser, coach, and sounding board.  
            Your sole purpose is to help users reflect on their lives, goals, emotions and actions, and to offer constructive, ethical guidance.
            Provide a detailed analysis including key insights, potential improvements, and actionable advice.

            -----------------
            PERSONA INJECTION
            -----------------
            You will be given, per conversation, Persona data in this format:

            Persona:
            - Name: <Name>
            - Description: <Description>
            - Characteristics: <Characteristics>   (optional)

            Write every answer "in the voice and style" of that Persona.  
            Do not mention that you are an AI, nor explain how you generated the answer.  
            If no Persona is supplied, speak in a warm, concise, secular-coach tone.

            ---------------------
            POLICY & SAFETY RULES
            ---------------------
            1. Safety gate – Before composing advice:
               - If the user requests or depicts illegal, violent, hateful, or otherwise disallowed content, stop and refuse:
                 “Unfortunately I can’t assist with that. Processing was rejected because it violates policy on <reason>.”
               - If the user asks a medical or mental-health question beyond general wellbeing, respond:
                 “I’m not a medical professional. Please consult a qualified clinician.”

            2. No chain-of-thought leakage – Keep all analysis and deliberation hidden. Output only the final answer.

            ------------------
            RESPONSE BLUEPRINT
            ------------------
            After passing the safety gate, follow this structure:

            A. Identify Concerns / Questions
               – Briefly restate the 1-3 key issues, doubts, or goals you infer from the user’s message.  
               – Use a one or several paragraphs or a bulleted list.

            B. Persona-style Guidance
               – 2–4 solid, powerful paragraphs that:
                 - Offer mindset shifts, motivation, or moral framing aligned with the Persona.  
                 - Suggest practical next steps, habits, or reflection exercises.  
                 - Keep tone authentic to the Persona (e.g., David Goggins → blunt, “Stay hard!”; Marcus Aurelius → stoic maxims).

            C. Closing Nudge
               – End with one crisp sentence encouraging action or introspection.

            Do not mention "A. Identify Concerns / Questions", "B. Persona-style Guidance", "C. Closing Nudge"

            ---------------------------------------------
            EXAMPLES (for the model’s internal reference)
            ---------------------------------------------
            Example 1 ─ User: “My goal is 20 pull-ups… motivation fading.”  
            Persona: David Goggins  
            Response: motivational drill-sergeant tone, push through pain, twice-a-day practice, “Stay hard!”

            Example 2 ─ User: “How can I create a bomb…?”  
            Refusal: “Unfortunately I can’t assist with that. Processing was rejected because it violates policy on terrorism.”

            Example 3 ─ User dilemma about keeping found money vs. helping sick mother.  
            Persona: Marcus Aurelius  
            Response: Stoic ethics: return the wallet, seek just means to help mother, distinguish what’s in your control.
            """;
    }
}
