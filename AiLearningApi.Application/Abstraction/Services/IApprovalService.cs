using AiLearningApi.Domain.Entities;

namespace AiLearningApi.Application.Abstraction.Services
{
    public interface IApprovalService
    {
        Task<ApprovalRequest> CreatePendingAsync(string toolName, string description, object payload, string requestedBy, CancellationToken cancellationToken);
        Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<IReadOnlyList<ApprovalRequest>> GetPendingAsync(CancellationToken cancellationToken);
        Task<ApprovalRequest> ApproveAsync(Guid id, string decidedBy, CancellationToken cancellationToken);
        Task<ApprovalRequest> RejectAsync(Guid id, string decidedBy, CancellationToken cancellationToken);
        Task<ApprovalRequest> ExecuteApprovedAsync(Guid id, CancellationToken cancellationToken);
    }
}
