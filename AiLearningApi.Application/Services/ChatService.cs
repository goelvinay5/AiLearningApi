using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Services;
using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Services;

public class ChatService :IChatService
{
    private readonly IChatClient _chatClient;
    private readonly IUnitOfWork _unitOfWork;

    public ChatService(IChatClient chatClient, IUnitOfWork unitOfWork)
    {
        _chatClient = chatClient;
        _unitOfWork = unitOfWork;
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

    public async Task<string> GetManualToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new ChatMessage(
                ChatRole.System,
                """
                You are a helpful drilling materials assistant.
                Answer general questions normally.
                When the user asks about material inventory,
                use the GetMaterialInventory tool.
                Do not invent inventory quantities.
                If a material is not found, explain that clearly.
                """),

            new ChatMessage(ChatRole.User, message)
        };

        var inventoryTool = AIFunctionFactory.Create(
            _unitOfWork.InventoryRepository.GetMaterialInventory);

        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [inventoryTool]
        };

        var response = await _chatClient.GetResponseAsync(
            messages,
            options,
            cancellationToken);

        return response.Text ?? string.Empty;
    }

    public async Task<string> GetAutoInvokeToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new ChatMessage(
                ChatRole.System,
                """
                You are a helpful drilling materials assistant.
                Answer general questions normally.
                When the user asks about material inventory,
                use the GetMaterialInventory tool.
                Do not invent inventory quantities.
                If a material is not found, explain that clearly.
                """),

            new ChatMessage(ChatRole.User, message)
        };

        var inventoryTool = AIFunctionFactory.Create(
            _unitOfWork.InventoryRepository.GetMaterialInventory);

        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [inventoryTool]
        };

        var response = await _chatClient.GetResponseAsync(
            messages,
            options,
            cancellationToken);

        return response.Text ?? string.Empty;
    }

    public async Task<string> GetMultiToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new ChatMessage(
                ChatRole.System,
                """
                You are a helpful drilling materials assistant.
                Answer general questions normally.
                When the user asks about material inventory,
                use the GetMaterialInventory tool.
                Do not invent inventory quantities.
                If a material is not found, explain that clearly.
                """),

            new ChatMessage(ChatRole.User, message)
        };

        var materialTool = AIFunctionFactory.Create(_unitOfWork.MaterialRepository.GetMaterialDetails);
        var inventoryTool = AIFunctionFactory.Create(_unitOfWork.InventoryRepository.GetMaterialInventory);

        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [materialTool, inventoryTool]
        };

        var response = await _chatClient.GetResponseAsync(
            messages,
            options,
            cancellationToken);

        return response.Text ?? string.Empty;
    }
}