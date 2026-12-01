namespace Data
{
    /// <summary>
    /// The silhouette of a tile (CC-018). Each block colour gets its own shape, so colours can be told apart
    /// without seeing colour. Which colour uses which shape is configuration (<see cref="BoardStyle"/>), not code.
    /// </summary>
    public enum TileShape
    {
        Circle,
        Triangle,
        Square,
        Star,
        Plus,
        Diamond,
        Hexagon,
    }
}
