

using AiLearningApi.Application.Abstraction.Repositories;
using System.ComponentModel;

namespace AiLearningApi.Infrastructure.Persistence.Repositories
{
    public class MaterialRepository: IMaterialRepository
    {
        [Description("Gets details of a material using its material number.")]
        public object GetMaterialDetails([Description("The material number, such as DP-100.")] string materialNumber)
        {
            var materials = new Dictionary<string, object>(
                StringComparer.OrdinalIgnoreCase)
            {
                ["DP-100"] = new
                {
                    MaterialNumber = "DP-100",
                    Description = "Drill Pipe",
                    Category = "Drilling Equipment"
                },
                ["DP-200"] = new
                {
                    MaterialNumber = "DP-200",
                    Description = "Casing Pipe",
                    Category = "Pipe"
                }
            };

            return materials.TryGetValue(materialNumber, out var material)
                ? material
                : new
                {
                    MaterialNumber = materialNumber,
                    Found = false,
                    Message = "Material not found."
                };
        }
    }
}
