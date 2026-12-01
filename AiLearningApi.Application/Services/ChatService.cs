using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Services;
using AiLearningApi.Application.Models;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Services;

public class ChatService : IChatService
{
    private readonly IChatClient _chatClient;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IApprovalService _approvalService;

    public ChatService(IChatClient chatClient, IUnitOfWork unitOfWork, IApprovalService approvalService)
    {
        _chatClient = chatClient;
        _unitOfWork = unitOfWork;
        _approvalService = approvalService;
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

    private static List<ChatMessage> CreateApprovalMessages(string message)
    {
        return new List<ChatMessage>
        {
            new ChatMessage(
                ChatRole.System,
                """
                You are a helpful materials assistant.
                Answer general questions normally.
                When the user requests an inventory quantity update, you must call RequestInventoryUpdateApproval.
                Never claim that inventory has been updated just because an approval request was created.
                Explain that the operation is waiting for human approval.
                Do not attempt to bypass the approval process.
                """
            ),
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

    //Human Approval Methods

    [Description("Creates a pending approval request for updating inventory. It does not update inventory.")]
    private async Task<RequestApprovalToolResult> RequestInventoryUpdateApproval([Description("The material number, such as MAT-1001.")] string materialNumber, [Description("The new inventory quantity.")] int newQuantity, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(materialNumber))
        {
            return new RequestApprovalToolResult
            {
                Success = false,
                Message = "Material number is required."
            };
        }

        if (newQuantity < 0)
        {
            return new RequestApprovalToolResult
            {
                Success = false,
                Message = "Inventory quantity cannot be negative."
            };
        }

        var payload = new UpdateInventoryPayload
        {
            MaterialNumber = materialNumber,
            NewQuantity = newQuantity
        };

        var approval = await _approvalService.CreatePendingAsync(
            toolName: "UpdateInventory",
            description: $"Update inventory for {materialNumber} to {newQuantity}",
            payload: payload,
            requestedBy: "demo-user",
            cancellationToken: cancellationToken);

        return new RequestApprovalToolResult
        {
            Success = true,
            ApprovalId = approval.Id,
            Status = approval.Status.ToString(),
            Message = "Inventory update request created. Human approval is required."
        };
    }

    public async Task<HumanApprovalChatResponse> GetHumanApprovalToolResponseAsync(string message, CancellationToken cancellationToken)
    {
        var messages = CreateApprovalMessages(message);
        // Register the approval tool
        var approvalTool = AIFunctionFactory.Create(RequestInventoryUpdateApproval, name: "RequestInventoryUpdateApproval");
        var options = new ChatOptions
        {
            Temperature = 0.2f,
            MaxOutputTokens = 500,
            Tools = [approvalTool]
        };
        Guid? approvalId = null;
        string? approvalStatus = null;
        // Manual tool-calling loop
        for (int iteration = 0; iteration < 5; iteration++)
        {
            var response = await _chatClient.GetResponseAsync(messages, options, cancellationToken);
            messages.AddMessages(response);
            var functionCalls = response.Messages.SelectMany(m => m.Contents.OfType<FunctionCallContent>()).ToList();
            // No more tool calls. Return the final AI response.
            if (functionCalls.Count == 0)
            {
                return new HumanApprovalChatResponse
                {
                    Message = response.Text ?? string.Empty,
                    ApprovalId = approvalId,
                    RequiresApproval = approvalId.HasValue,
                    Status = approvalStatus
                };
            }
            foreach (var functionCall in functionCalls)
            {
                object result;
                if (functionCall.Name == "RequestInventoryUpdateApproval")
                {
                    var arguments = functionCall.Arguments;

                    var materialNumber = string.Empty;
                    var quantityValue = string.Empty;

                    if (arguments != null)
                    {
                        if (arguments.TryGetValue("materialNumber", out var materialNumberValue))
                        {
                            materialNumber = materialNumberValue?.ToString() ?? string.Empty;
                        }

                        if (arguments.TryGetValue("newQuantity", out var quantityValueObject))
                        {
                            quantityValue = quantityValueObject?.ToString() ?? string.Empty;
                        }
                    }

                    if (!int.TryParse(quantityValue, out var newQuantity))
                    {
                        result = new
                        {
                            Success = false,
                            Message = "Invalid inventory quantity."
                        };
                    }
                    else
                    {
                        var approvalResult = await RequestInventoryUpdateApproval(
                            materialNumber,
                            newQuantity,
                            cancellationToken);

                        result = approvalResult;

                        if (approvalResult.Success)
                        {
                            approvalId = approvalResult.ApprovalId;
                            approvalStatus = approvalResult.Status;
                        }
                    }
                }
                else
                {
                    result = new
                    {
                        Success = false,
                        Message = $"Unknown tool: {functionCall.Name}"
                    };
                }
                var functionResult = new FunctionResultContent(functionCall.CallId, result);
                messages.Add(new ChatMessage(ChatRole.Tool, [functionResult]));
            }
        }
        return new HumanApprovalChatResponse
        {
            Message = "Unable to complete the tool-calling conversation.",
            ApprovalId = approvalId,
            RequiresApproval = approvalId.HasValue,
            Status = approvalStatus
        };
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