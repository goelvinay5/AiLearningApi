namespace AiLearningApi.Application.Models
{
    public class UpdateInventoryPayload
    {
        public string MaterialNumber { get; set; } = string.Empty;
        public int NewQuantity { get; set; }
    }
}
