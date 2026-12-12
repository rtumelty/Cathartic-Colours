namespace Simulation
{
    /// <summary>
    /// A block's colour as three bits, one per primary: a mix is the OR of its parts and All is all three. The names are
    /// neutral (ADR-013): what a value is called and how it looks comes from the active palette map (paint: Red, Yellow,
    /// Blue, Orange, Purple, Green, Rainbow; light: Red, Green, Blue, Yellow, Magenta, Cyan, Rainbow). Saves and
    /// recorded games store the numbers.
    /// </summary>
    public enum BlockColor : byte
    {
        None = 0,
        PrimaryA = 1,
        PrimaryB = 2,
        PrimaryC = 4,
        MixAB = 3,
        MixAC = 5,
        MixBC = 6,
        All = 7
    }
}
