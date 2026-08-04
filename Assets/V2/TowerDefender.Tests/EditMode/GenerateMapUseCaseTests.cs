using NUnit.Framework;
using TowerDefender.Application.UseCases;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.UseCases;
using TowerDefender.Domain.ValueObjects;

namespace TowerDefender.Tests
{
    /// <summary>
    /// EditMode tests for GenerateMapUseCase (Application layer).
    /// Verifies the use-case orchestrates IMapGenerator and IMapRenderer correctly.
    /// </summary>
    public class GenerateMapUseCaseTests
    {
        [Test]
        public void Execute_WithFakes_CallsGeneratorThenRenderer()
        {
            var generator = new FakeMapGenerator();
            var renderer = new FakeMapRenderer();
            var useCase = new GenerateMapUseCase(generator, renderer);
            var config = new MapConfig(seed: 42, width: 16, height: 16);

            useCase.Execute(config);

            Assert.That(generator.GenerateCallCount, Is.EqualTo(1), "Generator should be called exactly once");
            Assert.That(renderer.RenderCallCount, Is.EqualTo(1), "Renderer should be called exactly once");
        }

        [Test]
        public void Execute_PassesConfigToGenerator()
        {
            var generator = new FakeMapGenerator();
            var renderer = new FakeMapRenderer();
            var useCase = new GenerateMapUseCase(generator, renderer);
            var config = new MapConfig(seed: 99, width: 32, height: 32);

            useCase.Execute(config);

            Assert.That(generator.LastConfig, Is.Not.Null);
            Assert.That(generator.LastConfig.Seed, Is.EqualTo(99));
        }

        [Test]
        public void Execute_PassesGeneratorOutputToRenderer()
        {
            var generator = new FakeMapGenerator();
            var renderer = new FakeMapRenderer();
            var useCase = new GenerateMapUseCase(generator, renderer);
            var config = new MapConfig(seed: 7, width: 8, height: 8);

            useCase.Execute(config);

            Assert.That(renderer.LastData, Is.Not.Null);
            Assert.That(renderer.LastData, Is.SameAs(generator.LastData),
                "Renderer should receive the exact MapData produced by the generator");
        }

        /// <summary>
        /// Fake IMapGenerator that records invocations and returns a minimal valid MapData.
        /// </summary>
        private sealed class FakeMapGenerator : IMapGenerator
        {
            public int GenerateCallCount { get; private set; }
            public MapConfig LastConfig { get; private set; }
            public MapData LastData { get; private set; }

            public MapData Generate(MapConfig config)
            {
                GenerateCallCount++;
                LastConfig = config;

                var heights = new float[config.Width, config.Height];
                var path = new System.Collections.Generic.List<PathNode>
                {
                    new(0, config.Height / 2, 0f, config.Height / 2f * 2f, 0f),
                    new(config.Width - 1, config.Height / 2,
                        (config.Width - 1f) * 2f, config.Height / 2f * 2f, 0f)
                };
                var castle = path[^1];
                var spawn = path[0];

                LastData = new MapData(config, heights, path, castle, spawn);
                return LastData;
            }
        }

        /// <summary>
        /// Fake IMapRenderer that records invocations.
        /// </summary>
        private sealed class FakeMapRenderer : IMapRenderer
        {
            public int RenderCallCount { get; private set; }
            public MapData LastData { get; private set; }

            public void Render(MapData data)
            {
                RenderCallCount++;
                LastData = data;
            }
        }
    }
}
