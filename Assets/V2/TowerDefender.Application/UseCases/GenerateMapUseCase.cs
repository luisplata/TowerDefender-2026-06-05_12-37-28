using TowerDefender.Domain.Entities;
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

        /// <summary>
        /// The most recently generated MapData (P1). The renderer consumes the
        /// data transiently; this reference keeps the path cells queryable at
        /// runtime (IMapQuery/MapQuery serve from here).
        /// </summary>
        public MapData LastGenerated { get; private set; }

        public void Execute(MapConfig config)
        {
            var data = _generator.Generate(config);
            LastGenerated = data;
            _renderer.Render(data);
        }
    }
}
