using Data;
using Simulation;
using UnityEngine;

namespace Gameplay.Board
{
    /// <summary>
    /// The objects that draw one block (CC-018.3): a tile mesh with a halo quad behind it, or, for the next-spawn
    /// indicator, a ping quad. They belong to a <see cref="TileVisualPool"/>, which creates them once and hands
    /// them out again, so a move never allocates. The fields are the state last applied, which the pool uses to
    /// skip work that wouldn't change anything and tests read to check what is on screen.
    /// </summary>
    public sealed class TileVisual
    {
        internal GameObject Root;
        internal Transform MeshTransform;
        internal Transform HaloTransform;
        internal Transform PingTransform;
        internal MeshFilter MeshFilter;
        internal MeshRenderer MeshRenderer;
        internal MeshRenderer HaloRenderer;
        internal MeshRenderer PingRenderer;

        internal bool Applied;
        internal bool InUse;
        internal Color AppliedColour;

        /// <summary>Whether this visual is the next-spawn indicator's ping rather than a tile.</summary>
        public bool IsIndicator { get; internal set; }

        /// <summary>The block colour last drawn (meaningless for the indicator).</summary>
        public BlockColor Colour { get; internal set; }

        /// <summary>The block size last drawn.</summary>
        public BlockSize Size { get; internal set; }

        /// <summary>The shape of the tile mesh; null for the indicator, which has no tile shape.</summary>
        public TileShape? Shape { get; internal set; }

        /// <summary>The mesh the tile is drawn with (null for the indicator).</summary>
        public Mesh Mesh => IsIndicator || MeshFilter == null ? null : MeshFilter.sharedMesh;

        /// <summary>World position of the cell the visual sits in.</summary>
        public Vector3 Position => Root.transform.position;

        /// <summary>Width of the tile in world units (its mesh's scale); 0 for the indicator.</summary>
        public float Width => IsIndicator ? 0f : MeshTransform.localScale.x;

        /// <summary>Whether the visual is handed out (drawn) rather than waiting in the pool.</summary>
        public bool IsActive => InUse;
    }
}
