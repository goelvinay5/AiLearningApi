using AiLearningApi.Domain.Entities;

namespace AiLearningApi.Application.Abstraction;

public interface IApprovalStore
{
    Task CreateAsync(ApprovalRequest request, CancellationToken cancellationToken);
    Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ApprovalRequest>> GetAllAsync(CancellationToken cancellationToken);
    Task UpdateAsync(ApprovalRequest request, CancellationToken cancellationToken);
}