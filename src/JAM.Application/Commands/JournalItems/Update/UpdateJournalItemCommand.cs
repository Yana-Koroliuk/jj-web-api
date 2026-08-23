using AutoMapper;
using FluentValidation;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.JournalItems.Update;

public record UpdateJournalItemCommand(int Id, string Content, int? Mood, List<int>? TagIds) : IRequest<int>;

public class UpdateJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<UpdateJournalItemCommand, int>
{
    public async Task<int> Handle(UpdateJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken)
                ?? throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");

        List<Tag> tags = [];
        if (request.TagIds != null && request.TagIds.Count != 0)
        {
            tags = await context.Tags
                .Where(t => request.TagIds.Contains(t.Id) && t.UserId == userContext.UserId)
                .ToListAsync(cancellationToken);

            if (tags.Count != request.TagIds.Count)
            {
                throw new ValidationException("One or more tags are invalid.");
            }
        }
        
        mapper.Map(request, journalItem);
        journalItem.Tags = tags;
     
        await context.SaveChangesAsync(cancellationToken);

        return journalItem.Id;
    }
}
