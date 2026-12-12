using System;

namespace Simulation
{
    /// <summary>
    /// One cell of the board. A cell is empty when <see cref="Size"/> is <see cref="BlockSize.None"/>.
    /// </summary>
    public struct Block : IEquatable<Block>
    {
        public BlockColor Color;
        public BlockSize Size;

        /// <summary>
        /// The placeholder that becomes the next block on the following move. Its <see cref="Color"/> is the colour
        /// it will become (a decided indicator, CC-007), or Rainbow for a wildcard whose colour is drawn when it resolves.
        /// </summary>
        public bool IsIndicator;

        public static Block Empty => default;

        /// <summary>A wildcard indicator: Rainbow, its colour drawn when it resolves (the only kind before CC-007).</summary>
        public static Block Indicator => new Block
        {
            Color = BlockColor.Rainbow,
            Size = BlockSize.Small,
            IsIndicator = true
        };

        /// <summary>A decided indicator: it resolves into a Small block of <paramref name="color"/> with no draw (CC-007).</summary>
        public static Block IndicatorOf(BlockColor color) => new Block
        {
            Color = color,
            Size = BlockSize.Small,
            IsIndicator = true
        };

        /// <summary>
        /// An indicator whose colour isn't decided yet: Rainbow (as saved before CC-007) or None. It draws its colour
        /// when it resolves.
        /// </summary>
        public bool IsWildcardIndicator => IsIndicator && (Color == BlockColor.Rainbow || Color == BlockColor.None);

        public static Block Of(BlockColor color, BlockSize size) => new Block { Color = color, Size = size };

        public bool IsEmpty => Size == BlockSize.None;

        public bool Equals(Block other) =>
            Color == other.Color && Size == other.Size && IsIndicator == other.IsIndicator;

        public override bool Equals(object obj) => obj is Block other && Equals(other);

        public override int GetHashCode() => (int)Color | ((int)Size << 8) | ((IsIndicator ? 1 : 0) << 16);

        public static bool operator ==(Block a, Block b) => a.Equals(b);

        public static bool operator !=(Block a, Block b) => !a.Equals(b);

        public override string ToString() =>
            IsEmpty ? "." : IsWildcardIndicator ? "i" : IsIndicator ? $"i{Color}" : $"{Color}{Size}";
    }
}
