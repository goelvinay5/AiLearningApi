
using AiLearningApi.Application.Abstraction.Repositories;
using AiLearningApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AiLearningApi.Infrastructure.Persistence.Repositories;

public class ConversationRepository : IConversationRepository
{
    private readonly ApplicationDbContext _context;

    public ConversationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Conversation?> GetByIdAsync(Guid conversationId, CancellationToken cancellationToken = default)
    {
        return await _context.Conversations
            .Include(x => x.Messages)
            .AsSplitQuery()
            .FirstOrDefaultAsync(
                x => x.Id == conversationId,
                cancellationToken);
    }

    public async Task AddAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        await _context.Conversations.AddAsync(conversation, cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AddMessagesAsync(IEnumerable<ChatMessage> messages, CancellationToken cancellationToken = default)
    {
        await _context.ChatMessages.AddRangeAsync(messages, cancellationToken);
    }
}
