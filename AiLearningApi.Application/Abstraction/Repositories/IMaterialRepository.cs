using System.ComponentModel;

namespace AiLearningApi.Application.Abstraction.Repositories
{
    public interface IMaterialRepository
    {
        [Description("Gets details of a material using its material number.")]
        public object GetMaterialDetails([Description("The material number, such as DP-100.")] string materialNumber);
    }
}
