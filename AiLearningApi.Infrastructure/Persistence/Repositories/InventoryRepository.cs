using AiLearningApi.Application.Abstraction.Repositories;
using System.ComponentModel;

namespace AiLearningApi.Infrastructure.Persistence.Repositories
{
    public class InventoryRepository: IInventoryRepository
    {
        [Description("Gets available inventory for a material number.")]
        public object GetMaterialInventory([Description("The material number, such as DP-100.")] string materialNumber)
        {
            // Sample data for learning purposes.
            var inventory = new Dictionary<string, int>(
                StringComparer.OrdinalIgnoreCase)
            {
                ["DP-100"] = 250,
                ["DP-200"] = 150,
                ["DP-300"] = 75
            };

            if (!inventory.TryGetValue(materialNumber, out var quantity))
            {
                return new
                {
                    MaterialNumber = materialNumber,
                    Found = false,
                    Message = "Material was not found."
                };
            }

            return new
            {
                MaterialNumber = materialNumber,
                Found = true,
                AvailableQuantity = quantity
            };
        }
    }
}
