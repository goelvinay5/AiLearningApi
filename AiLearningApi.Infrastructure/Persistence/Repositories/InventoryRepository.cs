using AiLearningApi.Application.Abstraction.Repositories;
using System.ComponentModel;
using System.Text.Json;

namespace AiLearningApi.Infrastructure.Persistence.Repositories
{
    public class InventoryRepository : IInventoryRepository
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public InventoryRepository(string storagePath)
        {
            Directory.CreateDirectory(storagePath);
            _filePath = Path.Combine(storagePath, "inventory.json");
            if (!File.Exists(_filePath))
            {
                File.WriteAllText(_filePath, "[]");
            }
        }

        [Description("Gets available inventory for a material number.")]
        public object GetMaterialInventory([Description("The material number, such as DP-100.")] string materialNumber)
        {
            var json = File.ReadAllText(_filePath);
            var inventory = JsonSerializer.Deserialize<List<InventoryItem>>(json, JsonOptions) ?? [];
            var item = inventory.FirstOrDefault(x => x.MaterialNumber.Equals(materialNumber, StringComparison.OrdinalIgnoreCase));
            if (!item?.MaterialNumber.Equals(materialNumber, StringComparison.OrdinalIgnoreCase) ?? true)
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
                AvailableQuantity = item?.Quantity
            };
        }

        [Description("Updates the material's quantity. This operation requires human approval.")]
        public async Task UpdateQuantityAsync([Description("The material number.")] string materialNumber, [Description("The new material quantity.")] int newQuantity, CancellationToken cancellationToken)
        {
            await _semaphore.WaitAsync(cancellationToken);
            try
            {
                var json = await File.ReadAllTextAsync(_filePath, cancellationToken);
                var inventory = JsonSerializer.Deserialize<List<InventoryItem>>(json, JsonOptions) ?? [];
                var item = inventory.FirstOrDefault(x => x.MaterialNumber.Equals(materialNumber, StringComparison.OrdinalIgnoreCase));
                if (item is null)
                {
                    throw new KeyNotFoundException($"Material {materialNumber} was not found.");
                }

                if (newQuantity < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(newQuantity), "Inventory quantity cannot be negative.");
                }
                item.Quantity = newQuantity;
                var updatedJson = JsonSerializer.Serialize(inventory, JsonOptions);
                await File.WriteAllTextAsync(_filePath, updatedJson, cancellationToken);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private class InventoryItem
        {
            public string MaterialNumber { get; set; } = string.Empty;
            public int Quantity { get; set; }
        }
    }
}
