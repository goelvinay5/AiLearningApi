using AiLearningApi.Application.Abstraction.Services;
using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Services;

public class ChatService :IChatService
{
    private readonly IChatClient _chatClient;

    public ChatService(IChatClient chatClient)
    {
        _chatClient = chatClient;
    }

    public async Task<Domain.Entities.ChatResponse> GetResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = CreateMessages(message);
        var options = new ChatOptions
        {
            Temperature = 0.7f,
            MaxOutputTokens = 500
        };
        var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
        return new Domain.Entities.ChatResponse
        {
            Response = response.Text ?? string.Empty,
            InputTokenCount = response.Usage?.InputTokenCount.ToString() ?? "N/A",
            OutputTokenCount = response.Usage?.OutputTokenCount.ToString() ?? "N/A"
        };
    }

    // Streaming response
    public async IAsyncEnumerable<string> StreamResponseAsync(string message, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var messages = CreateMessages(message);
        var options = new ChatOptions
        {
            Temperature = 0.7f,
            MaxOutputTokens = 500
        };
        await foreach (var update in _chatClient.GetStreamingResponseAsync(messages, options, cancellationToken).WithCancellation(cancellationToken))
        {
            if (!string.IsNullOrEmpty(update.Text))
            {
                yield return update.Text;
            }
        }
    }

    private static List<ChatMessage> CreateMessages(string message)
    {
        return new List<ChatMessage>
        {
            new ChatMessage(ChatRole.System, "You are a helpful AI assistant. " + "Explain technical concepts in simple language."),
            new ChatMessage(ChatRole.User, message)
        };
    }
}