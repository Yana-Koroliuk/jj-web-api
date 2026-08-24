using AutoMapper;
using FluentValidation;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.JournalItems.Create;

public record CreateJournalItemCommand(int JournalId, string Content, int? Mood, List<int>? TagIds) : IRequest<int>;

public class CreateJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<CreateJournalItemCommand, int>
{
    public async Task<int> Handle(CreateJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals
            .FindAsync([request.JournalId], cancellationToken) 
            ?? throw new NotFoundException($"Journal with ID {request.JournalId} not found.");

        List<Tag> tags = [];
        if (request.TagIds != null && request.TagIds.Any())
        {
            tags = await context.Tags
                .Where(t => request.TagIds.Contains(t.Id) && t.UserId == userContext.UserId)
                .ToListAsync(cancellationToken);

            if (tags.Count != request.TagIds.Count)
            {
                throw new ValidationException("One or more tags are invalid.");
            }
        }
      
        var journalItem = mapper.Map<JournalItem>(request);
        journalItem.Tags = tags;
        journalItem.UserId = userContext.UserId;

        context.JournalItems.Add(journalItem);
        await context.SaveChangesAsync(cancellationToken);

        return journalItem.Id;
    }
}
