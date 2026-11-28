using AiLearningApi.Application.Abstraction.Repositories;

namespace AiLearningApi.Application.Abstraction
{
    public interface IUnitOfWork
    {
        public IInventoryRepository InventoryRepository { get; }
        public IMaterialRepository MaterialRepository { get; }
    }
}
