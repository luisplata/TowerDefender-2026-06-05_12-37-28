using System;
using System.Collections.Generic;
using TowerDefender.Domain.Entities;
using TowerDefender.Domain.Ports;
using TowerDefender.Domain.ValueObjects;
using UnityEngine;

namespace TowerDefender.Infrastructure.UnityAdapters
{
    /// <summary>
    /// Generates MapData using FastNoiseLite (OpenSimplex2 + FBM) for heightmap
    /// generation and an A* valley walk for pathfinding from Spawn to Castle.
    /// </summary>
    public sealed class FastNoiseMapGenerator : IMapGenerator
    {
        private const float ValleyThreshold = 0.25f;
        private const float SlopeExponent = 1.5f;

        public MapData Generate(MapConfig config)
        {
            // 1. Generate heightmap
            float[,] heights = GenerateHeightmap(config);

            // 2. Find spawn on farthest edge from center
            int centerX = config.Width / 2;
            int centerY = config.Height / 2;
            var spawn = FindSpawnPosition(heights, config, centerX, centerY);

            // 3. Find castle near center in valley
            var castle = FindCastlePosition(heights, config, centerX, centerY);

            // 4. A* valley walk from spawn to castle
            var path = FindValleyPath(heights, config, spawn, castle);

            // 5. Convert to world coordinates
            var pathNodes = ConvertToPathNodes(path, config);
            var castleNode = ConvertToPathNode(castle.x, castle.y, config, heights[castle.x, castle.y]);
            var spawnNode = ConvertToPathNode(spawn.x, spawn.y, config, heights[spawn.x, spawn.y]);

            return new MapData(config, heights, pathNodes, castleNode, spawnNode);
        }

        private float[,] GenerateHeightmap(MapConfig config)
        {
            var noise = new FastNoiseLite();
            noise.SetSeed(config.Seed);
            noise.SetNoiseType(FastNoiseLite.NoiseType.OpenSimplex2);
            noise.SetFractalType(FastNoiseLite.FractalType.FBm);
            noise.SetFractalOctaves(config.Octaves);
            noise.SetFractalLacunarity(config.Lacunarity);
            noise.SetFractalGain(config.Persistence);
            noise.SetFrequency(config.NoiseScale);

            var heights = new float[config.Width, config.Height];

            for (int x = 0; x < config.Width; x++)
            for (int y = 0; y < config.Height; y++)
            {
                float raw = noise.GetNoise(x, y);
                // Normalize from [-1, 1] to [0, 1]
                float normalized = (raw + 1f) / 2f;
                // Clamp to ensure [0, 1] range
                normalized = Mathf.Clamp01(normalized);
                // Apply slope exponent for terrain shaping
                normalized = Mathf.Pow(normalized, SlopeExponent);
                heights[x, y] = normalized;
            }

            return heights;
        }

        private static (int x, int y) FindSpawnPosition(float[,] heights, MapConfig config, int centerX, int centerY)
        {
            // Find the valley cell (height < ValleyThreshold) on the farthest edge from center
            int farthestDist = -1;
            int bestX = 0;
            int bestY = 0;

            // Check all four edges
            // Top edge (y = 0)
            for (int x = 0; x < config.Width; x++)
            {
                CheckEdgeCell(heights, x, 0, centerX, centerY, ref farthestDist, ref bestX, ref bestY);
            }
            // Bottom edge (y = Height-1)
            for (int x = 0; x < config.Width; x++)
            {
                CheckEdgeCell(heights, x, config.Height - 1, centerX, centerY, ref farthestDist, ref bestX, ref bestY);
            }
            // Left edge (x = 0)
            for (int y = 0; y < config.Height; y++)
            {
                CheckEdgeCell(heights, 0, y, centerX, centerY, ref farthestDist, ref bestX, ref bestY);
            }
            // Right edge (x = Width-1)
            for (int y = 0; y < config.Height; y++)
            {
                CheckEdgeCell(heights, config.Width - 1, y, centerX, centerY, ref farthestDist, ref bestX, ref bestY);
            }

            // If no valley cell found on edge, pick the lowest height cell on the farthest edge
            if (farthestDist < 0)
            {
                return FindLowestEdgeCell(heights, config, centerX, centerY);
            }

            return (bestX, bestY);
        }

        private static void CheckEdgeCell(float[,] heights, int x, int y, int centerX, int centerY,
            ref int farthestDist, ref int bestX, ref int bestY)
        {
            if (heights[x, y] < ValleyThreshold)
            {
                int dx = x - centerX;
                int dy = y - centerY;
                int dist = dx * dx + dy * dy;
                if (dist > farthestDist)
                {
                    farthestDist = dist;
                    bestX = x;
                    bestY = y;
                }
            }
        }

        private static (int x, int y) FindLowestEdgeCell(float[,] heights, MapConfig config, int centerX, int centerY)
        {
            float lowestHeight = float.MaxValue;
            int bestX = 0;
            int bestY = 0;
            int farthestDist = -1;

            void CheckCell(int x, int y)
            {
                int dx = x - centerX;
                int dy = y - centerY;
                int dist = dx * dx + dy * dy;
                float h = heights[x, y];

                if (h < lowestHeight || (Math.Abs(h - lowestHeight) < 0.001f && dist > farthestDist))
                {
                    lowestHeight = h;
                    farthestDist = dist;
                    bestX = x;
                    bestY = y;
                }
            }

            for (int x = 0; x < config.Width; x++) { CheckCell(x, 0); CheckCell(x, config.Height - 1); }
            for (int y = 0; y < config.Height; y++) { CheckCell(0, y); CheckCell(config.Width - 1, y); }

            return (bestX, bestY);
        }

        private static (int x, int y) FindCastlePosition(float[,] heights, MapConfig config, int centerX, int centerY)
        {
            // Radial search from center for a valley cell
            int maxRadius = Math.Max(config.Width, config.Height) / 4;
            for (int r = 0; r <= maxRadius; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Math.Abs(dx) != r && Math.Abs(dy) != r) continue; // only perimeter

                    int x = centerX + dx;
                    int y = centerY + dy;
                    if (x < 0 || x >= config.Width || y < 0 || y >= config.Height) continue;

                    if (heights[x, y] < ValleyThreshold)
                        return (x, y);
                }
            }

            // Fallback: return center even if not valley
            int clampedX = Mathf.Clamp(centerX, 0, config.Width - 1);
            int clampedY = Mathf.Clamp(centerY, 0, config.Height - 1);
            return (clampedX, clampedY);
        }

        private static List<(int x, int y)> FindValleyPath(
            float[,] heights, MapConfig config, (int x, int y) start, (int x, int y) goal)
        {
            // A* search: 4-directional, cost = cell height, heuristic = Manhattan distance
            // Use a simple list-based priority queue (sorted by fScore + tie-breaker)
            var openList = new List<(float fScore, int x, int y)>();
            var gScore = new Dictionary<(int, int), float>();
            var cameFrom = new Dictionary<(int, int), (int, int)>();

            float Heuristic(int x, int y) => Math.Abs(x - goal.x) + Math.Abs(y - goal.y);

            gScore[(start.x, start.y)] = 0f;
            openList.Add((Heuristic(start.x, start.y), start.x, start.y));

            var neighbors = new[] { (0, -1), (0, 1), (-1, 0), (1, 0) };
            int tieBreaker = 0;

            while (openList.Count > 0)
            {
                // Find lowest fScore
                int bestIdx = 0;
                float bestF = openList[0].fScore;
                for (int i = 1; i < openList.Count; i++)
                {
                    if (openList[i].fScore < bestF)
                    {
                        bestF = openList[i].fScore;
                        bestIdx = i;
                    }
                }

                var current = openList[bestIdx];
                openList.RemoveAt(bestIdx);

                int cx = current.x;
                int cy = current.y;

                if (cx == goal.x && cy == goal.y)
                {
                    return ReconstructPath(cameFrom, (cx, cy), start);
                }

                foreach (var (dx, dy) in neighbors)
                {
                    int nx = cx + dx;
                    int ny = cy + dy;

                    if (nx < 0 || nx >= config.Width || ny < 0 || ny >= config.Height)
                        continue;

                    float moveCost = heights[nx, ny] + 0.01f; // small bias against water
                    float tentativeG = gScore[(cx, cy)] + moveCost;

                    if (!gScore.ContainsKey((nx, ny)) || tentativeG < gScore[(nx, ny)])
                    {
                        gScore[(nx, ny)] = tentativeG;
                        cameFrom[(nx, ny)] = (cx, cy);
                        float f = tentativeG + Heuristic(nx, ny) + tieBreaker * 0.0001f;
                        tieBreaker++;
                        openList.Add((f, nx, ny));
                    }
                }
            }

            // Fallback: greedy search (always move to lowest neighbor)
            return GreedyFallback(heights, config, start, goal);
        }

        private static List<(int x, int y)> GreedyFallback(
            float[,] heights, MapConfig config, (int x, int y) start, (int x, int y) goal)
        {
            var path = new List<(int x, int y)> { start };
            var visited = new HashSet<(int, int)> { start };
            var current = start;

            var neighbors = new[] { (0, -1), (0, 1), (-1, 0), (1, 0) };
            int maxIterations = config.Width * config.Height * 2;

            while ((current.x != goal.x || current.y != goal.y) && path.Count < maxIterations)
            {
                float bestHeight = float.MaxValue;
                (int x, int y) bestNeighbor = current;

                foreach (var (dx, dy) in neighbors)
                {
                    int nx = current.x + dx;
                    int ny = current.y + dy;

                    if (nx < 0 || nx >= config.Width || ny < 0 || ny >= config.Height)
                        continue;
                    if (visited.Contains((nx, ny)))
                        continue;

                    if (heights[nx, ny] < bestHeight)
                    {
                        bestHeight = heights[nx, ny];
                        bestNeighbor = (nx, ny);
                    }
                }

                if (bestNeighbor == current) break; // stuck
                visited.Add(bestNeighbor);
                path.Add(bestNeighbor);
                current = bestNeighbor;
            }

            // Ensure goal is included
            if (path[^1].x != goal.x || path[^1].y != goal.y)
            {
                path.Add(goal);
            }

            return path;
        }

        private static List<(int x, int y)> ReconstructPath(
            Dictionary<(int, int), (int, int)> cameFrom, (int x, int y) current, (int x, int y) start)
        {
            var path = new List<(int x, int y)> { current };
            while (current.x != start.x || current.y != start.y)
            {
                current = cameFrom[current];
                path.Add(current);
            }
            path.Reverse();
            return path;
        }

        private static IReadOnlyList<PathNode> ConvertToPathNodes(List<(int x, int y)> path, MapConfig config)
        {
            var nodes = new PathNode[path.Count];
            for (int i = 0; i < path.Count; i++)
            {
                var (x, y) = path[i];
                nodes[i] = ConvertToPathNode(x, y, config, 0f);
            }
            return nodes;
        }

        private static PathNode ConvertToPathNode(int gridX, int gridY, MapConfig config, float height)
        {
            // World coordinates point to the CENTER of the cell so entities walk
            // along the middle of the painted path, not its edge.
            float worldX = (gridX + 0.5f) * config.TerrainScale;
            float worldZ = (gridY + 0.5f) * config.TerrainScale;
            float worldY = height * config.TerrainScale;
            return new PathNode(gridX, gridY, worldX, worldZ, worldY);
        }
    }
}
