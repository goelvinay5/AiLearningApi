using AiLearningApi.Application.Abstraction;
using AiLearningApi.Application.Abstraction.Repositories;
using AiLearningApi.Infrastructure.Persistence.Repositories;

namespace AiLearningApi.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private readonly IInventoryRepository _inventoryRepository;
    public UnitOfWork(ApplicationDbContext context, IInventoryRepository inventoryRepository)
    {
        _context = context;
        _inventoryRepository = inventoryRepository;
    }

    public IInventoryRepository InventoryRepository => _inventoryRepository;
    private IMaterialRepository? _materialRepository;
    public IMaterialRepository MaterialRepository
    {
        get
        {
            _materialRepository ??= new MaterialRepository();
            return _materialRepository;
        }
    }
}