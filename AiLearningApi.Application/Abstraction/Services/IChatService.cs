using AiLearningApi.Application.Models;
using System.Runtime.CompilerServices;

namespace AiLearningApi.Application.Abstraction.Services
{
    public interface IChatService
    {
        Task<Domain.Entities.ChatResponse> GetResponseAsync(string message, CancellationToken cancellationToken);
        IAsyncEnumerable<string> StreamResponseAsync(string message, [EnumeratorCancellation] CancellationToken cancellationToken = default);
        Task<string> GetManualToolResponseAsync(string message, CancellationToken cancellationToken);
        Task<string> GetAutoInvokeToolResponseAsync(string message, CancellationToken cancellationToken);
        Task<string> GetMultiToolResponseAsync(string message, CancellationToken cancellationToken);
        Task<HumanApprovalChatResponse> GetHumanApprovalToolResponseAsync(string message, CancellationToken cancellationToken);
        Task<EmployeeResponse?> GetStructuredEmployeeResponseAsync(string prompt, CancellationToken cancellationToken);
    }
}
