using System.ComponentModel.DataAnnotations;

namespace AiLearningApi.Domain.Entities;

public class ChatRequest
{
    [Required]
    [MinLength(1)]
    public string Message { get; set; } = string.Empty;
    public Guid? ConversationId { get; set; }
}
