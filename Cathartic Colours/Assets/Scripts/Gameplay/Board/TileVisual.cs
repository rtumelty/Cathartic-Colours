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
        internal float AppliedFlash;
        internal float AppliedBrightness = 1f;
        internal float RequestedBrightness = 1f; // what SetBrightness was asked for; the pool's fade scales it

        /// <summary>What the visual is animating (CC-018.4); owned by <see cref="BoardAnimator"/>.</summary>
        internal readonly TileMotion Motion = new TileMotion();
        internal bool Animating;

        /// <summary>The board cell the visual stands for (where it rests once its motion ends).</summary>
        public Vector2Int Cell { get; internal set; }

        /// <summary>Whether a slide, pop, appear or disappear is still running on this visual.</summary>
        public bool IsAnimating => Animating;

        /// <summary>The visual's animation scale (1 at rest, 0 when grown from nothing or shrunk away).</summary>
        public Vector3 AnimationScale => Root.transform.localScale;

        /// <summary>Whether this visual is the next-spawn indicator's ping rather than a tile.</summary>
        public bool IsIndicator { get; internal set; }

        /// <summary>The block colour last drawn; for the indicator, the colour it will become (Rainbow for a wildcard, CC-007).</summary>
        public BlockColor Colour { get; internal set; }

        /// <summary>The block size last drawn.</summary>
        public BlockSize Size { get; internal set; }

        /// <summary>
        /// The shape of the tile mesh, or for the indicator the shape its ping shows (CC-007); null for a wildcard
        /// indicator, which shows the neutral outline no tile uses.
        /// </summary>
        public TileShape? Shape { get; internal set; }

        /// <summary>The colour the indicator's ping is drawn in: the incoming tile's, or the neutral ping colour (CC-007).</summary>
        public Color PingColour { get; internal set; }

        /// <summary>The mesh the tile is drawn with (null for the indicator).</summary>
        public Mesh Mesh => IsIndicator || MeshFilter == null ? null : MeshFilter.sharedMesh;

        /// <summary>World position of the cell the visual sits in.</summary>
        public Vector3 Position => Root.transform.position;

        /// <summary>Width of the tile in world units (its mesh's scale); 0 for the indicator.</summary>
        public float Width => IsIndicator ? 0f : MeshTransform.localScale.x;

        /// <summary>The visual's own brightness (1 = full; the game-over dim lowers it, CC-018.6), without the board's fade-in.</summary>
        public float Brightness => RequestedBrightness;

        /// <summary>The brightness actually written to the shader: <see cref="Brightness"/> times the board's fade-in (CC-059.1).</summary>
        public float DrawnBrightness => AppliedBrightness;

        /// <summary>Whether the visual is handed out (drawn) rather than waiting in the pool.</summary>
        public bool IsActive => InUse;

        /// <summary>
        /// A float as the tile's mesh renderer holds it in its property block (0 when never set); tests read what is
        /// really drawn (CC-075.2: <c>_Rainbow</c>, <c>_Brightness</c>, <c>_Flash</c>).
        /// </summary>
        public float TileProperty(string name)
        {
            var block = new MaterialPropertyBlock();
            MeshRenderer.GetPropertyBlock(block);
            return block.GetFloat(name);
        }

        /// <summary>The base colour the tile's mesh renderer holds in its property block (CC-075.4: tests read the drawn colour).</summary>
        public Color TileColour
        {
            get
            {
                var block = new MaterialPropertyBlock();
                MeshRenderer.GetPropertyBlock(block);
                return block.GetColor("_BaseColor");
            }
        }

        /// <summary>A float as the halo renderer holds it in its property block (0 when never set).</summary>
        public float HaloProperty(string name)
        {
            var block = new MaterialPropertyBlock();
            HaloRenderer.GetPropertyBlock(block);
            return block.GetFloat(name);
        }
    }
}
