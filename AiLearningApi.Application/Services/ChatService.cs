using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Services;
using Microsoft.Extensions.AI;
using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Services;

public class ChatService : IChatService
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

    private static List<ChatMessage> CreateToolMessages(string message)
    {
        return new List<ChatMessage>
        {
            new ChatMessage(ChatRole.System,
                    """
                        You are a helpful materials assistant. Answer general questions normally.                
                        When the user asks about material inventory, use the GetMaterialInventory tool.
                        Do not invent inventory quantities. If a material is not found, explain that clearly.
                    """),
            new ChatMessage(ChatRole.User, message)
        };
    }

    public async Task<string> GetManualToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        // create chat messages
        var messages = CreateToolMessages(message);

        // Register Tool
        var inventoryTool = AIFunctionFactory.Create(_unitOfWork.InventoryRepository.GetMaterialInventory, name: "GetMaterialInventory");

        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [inventoryTool]
        };

        // Send question and tools to AI
        var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);

        messages.AddMessages(response);

        // Get tool calls requested by AI
        List<FunctionCallContent> functionCalls = response.Messages
            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
            .ToList();

        if (functionCalls.Count == 0)
        {
            return "Invalid request";
        }

        // Run requested tools
        foreach (FunctionCallContent fc in functionCalls)
        {
            var callId = fc.CallId;
            var toolName = fc.Name;
            object result = "";

            if (fc.Name == "GetMaterialInventory")
            {
                var materialNumber = fc.Arguments?["materialNumber"]?.ToString() ?? "";
                result = _unitOfWork.InventoryRepository.GetMaterialInventory(materialNumber);
            }

            // FunctionResultContent automatically converts the object to JSON for the AI
            FunctionResultContent functionResultContent = new FunctionResultContent(callId, result);
            messages.Add(new ChatMessage(ChatRole.Tool, [functionResultContent]));
        }

        // 8. AI reads the object list, filters it, and gives the final answer
        ChatResponse finalResponse = await _chatClient.GetResponseAsync(messages, options, cancellationToken);

        return finalResponse.Text ?? string.Empty;
    }

    public async Task<string> GetAutoInvokeToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = CreateToolMessages(message);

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
        var messages = CreateToolMessages(message);

        var materialTool = AIFunctionFactory.Create(_unitOfWork.MaterialRepository.GetMaterialDetails, name: "GetMaterialDetails");
        var inventoryTool = AIFunctionFactory.Create(_unitOfWork.InventoryRepository.GetMaterialInventory, name: "GetMaterialInventory");

        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [materialTool, inventoryTool]
        };

        while (true)
        {
            // Send question and tools to AI
            var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);

            messages.AddMessages(response);

            // Get tool calls requested by AI
            List<FunctionCallContent> functionCalls = response.Messages
                .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
                .ToList();

            if (functionCalls.Count == 0)
            {
                // 8. AI reads the object list, filters it, and gives the final answer
                ChatResponse finalResponse = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
                return finalResponse.Text ?? string.Empty;
            }

            // Run requested tools
            foreach (FunctionCallContent fc in functionCalls)
            {
                var callId = fc.CallId;
                var toolName = fc.Name;
                object result = "";

                if (fc.Name == "GetMaterialInventory")
                {
                    var materialNumber = fc.Arguments?["materialNumber"]?.ToString() ?? "";
                    result = _unitOfWork.InventoryRepository.GetMaterialInventory(materialNumber);
                }
                else if (fc.Name == "GetMaterialDetails")
                {
                    var materialNumber = fc.Arguments?["materialNumber"]?.ToString() ?? "";
                    result = _unitOfWork.MaterialRepository.GetMaterialDetails(materialNumber);
                }

                // FunctionResultContent automatically converts the object to JSON for the AI
                FunctionResultContent functionResultContent = new FunctionResultContent(callId, result);
                messages.Add(new ChatMessage(ChatRole.Tool, [functionResultContent]));
            }
        }
    }

    //public async Task<string> RunHumanApproval(string message, CancellationToken cancellationToken)
    //{
    //    var messages = CreateToolMessages(message);

    //    var inventoryTool = AIFunctionFactory.Create(_unitOfWork.InventoryRepository.GetMaterialInventory, name: "GetMaterialInventory");

    //    var options = new ChatOptions
    //    {
    //        Temperature = 0.2f,
    //        MaxOutputTokens = 500,
    //        Tools = [inventoryTool]
    //    };

    //    while (true)
    //    {
    //        // Send question and tools to AI
    //        var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);

    //        messages.AddMessages(response);

    //        // Get tool calls requested by AI
    //        List<FunctionCallContent> functionCalls = response.Messages
    //            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
    //            .ToList();

    //        if (functionCalls.Count == 0)
    //        {
    //            // 8. AI reads the object list, filters it, and gives the final answer
    //            ChatResponse finalResponse = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
    //            return finalResponse.Text ?? string.Empty;
    //        }

    //        foreach (FunctionCallContent fc in functionCalls)
    //        {
    //            object result;

    //            if (fc.Name == "GetMaterialInventory")
    //            {
    //                var materialNumber = fc.Arguments?["materialNumber"]?.ToString() ?? "";
    //                result = _unitOfWork.InventoryRepository.GetMaterialInventory(materialNumber);
    //            }
    //            else if (fc.Name == "UpdateMaterialInventory")
    //            {
    //                string name = fc.Arguments?["materialNumber"]?.ToString() ?? "";
    //                string quantity = fc.Arguments?["quantity"]?.ToString() ?? "";

    //                Console.Write("Approve this operation? (yes/no): ");

    //                string? approval = Console.ReadLine();

    //                if (string.Equals(
    //                    approval,
    //                    "yes",
    //                    StringComparison.OrdinalIgnoreCase))
    //                {
    //                    result = UpdateEmployeeRole(
    //                        name,
    //                        newRole);
    //                }
    //                else
    //                {
    //                    result = new
    //                    {
    //                        Success = false,
    //                        Message = "The operation was rejected."
    //                    };
    //                }
    //            }
    //            else
    //            {
    //                result = new
    //                {
    //                    Success = false,
    //                    Message = $"Unknown tool: {fc.Name}"
    //                };
    //            }

    //            FunctionResultContent functionResult =
    //                new FunctionResultContent(
    //                    fc.CallId,
    //                    result);

    //            chatMessages.Add(
    //                new ChatMessage(
    //                    ChatRole.Tool,
    //                    [functionResult]));
    //        }
    //    }
    //}
}