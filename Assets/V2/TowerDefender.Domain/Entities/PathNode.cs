namespace TowerDefender.Domain.Entities
{
    /// <summary>
    /// A node in the valley path from Spawn to Castle.
    /// Stores both grid coordinates and world-space positions.
    /// </summary>
    public readonly struct PathNode
    {
        public int X { get; }
        public int Y { get; }
        public float WorldX { get; }
        public float WorldZ { get; }
        public float WorldY { get; }

        public PathNode(int x, int y, float worldX, float worldZ, float worldY)
        {
            X = x;
            Y = y;
            WorldX = worldX;
            WorldZ = worldZ;
            WorldY = worldY;
        }
    }
}
