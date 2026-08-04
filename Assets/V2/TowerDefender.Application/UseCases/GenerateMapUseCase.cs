using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Application.UseCases
{
    /// <summary>
    /// Pure orchestration: GenerateMapUseCase delegates to IMapGenerator
    /// for computation and IMapRenderer for scene rendering.
    /// No Unity dependency (Application asmdef).
    /// </summary>
    public sealed class GenerateMapUseCase : IGenerateMap
    {
        private readonly IMapGenerator _generator;
        private readonly IMapRenderer _renderer;

        public GenerateMapUseCase(IMapGenerator generator, IMapRenderer renderer)
        {
            _generator = generator;
            _renderer = renderer;
        }

        public void Execute(MapConfig config)
        {
            var data = _generator.Generate(config);
            _renderer.Render(data);
        }
    }
}
