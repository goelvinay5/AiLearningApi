namespace AiLearningApi.Application.Models
{
    public class HumanApprovalChatResponse
    {
        public string Message { get; set; } = string.Empty;
        public Guid? ApprovalId { get; set; }
        public bool RequiresApproval { get; set; }
        public string? Status { get; set; }
    }
}
