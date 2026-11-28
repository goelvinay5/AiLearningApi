using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Repositories;
using AiLearningApi.Infrastructure.Persistence.Repositories;

namespace AiLearningApi.Infrastructure.Persistence
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }
        private IInventoryRepository? _inventoryRepository;
        public IInventoryRepository InventoryRepository
        {
            get
            {
                if(_inventoryRepository == null)
                {
                    _inventoryRepository = new InventoryRepository();
                }
                return _inventoryRepository;
            }
        }

        private IMaterialRepository? _materialRepository;
        public IMaterialRepository MaterialRepository
        {
            get
            {
                if (_materialRepository == null)
                {
                    _materialRepository = new MaterialRepository();
                }
                return _materialRepository;
            }
        }

    }
}
