namespace TowerDefender.Domain.ValueObjects
{
    /// <summary>
    /// A cell position in the map grid. Engine-free (Domain asmdef
    /// noEngineReferences:true — same pattern as PathNode), so the map query
    /// port stays pure C#. X and Y are grid coordinates, not world units.
    /// </summary>
    public readonly struct GridCoord
    {
        public int X { get; }
        public int Y { get; }

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}
