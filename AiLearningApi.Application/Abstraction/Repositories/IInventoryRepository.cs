using System.ComponentModel;

namespace AiLearningApi.Application.Abstraction.Repositories
{
    public interface IInventoryRepository
    {
        [Description("Gets available inventory for a material number.")]
        object GetMaterialInventory([Description("The material number, such as DP-100.")] string materialNumber);
        Task UpdateQuantityAsync(string materialNumber, int newQuantity, CancellationToken cancellationToken);
    }
}
