namespace AiLearningApi.Application.Models;

public class RequestApprovalToolResult
{
    public bool Success { get; set; }
    public Guid? ApprovalId { get; set; }
    public string? Status { get; set; }
    public string Message { get; set; } = string.Empty;
}