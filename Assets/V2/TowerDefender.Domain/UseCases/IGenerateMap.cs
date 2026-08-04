using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Domain.UseCases
{
    /// <summary>
    /// Use-case contract for generating a map with a given configuration.
    /// Defined in Domain as a pure contract; implemented by Application.
    /// </summary>
    public interface IGenerateMap
    {
        void Execute(MapConfig config);
    }
}
