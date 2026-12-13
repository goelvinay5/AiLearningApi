namespace AiLearningApi.Domain.Entities;

public class ChatResponse
{
    public Guid ConversationId { get; set; }
    public string Response { get; set; } = string.Empty;
    public string InputTokenCount { get; set; } = string.Empty;
    public string OutputTokenCount { get; set; } = string.Empty;
}
