using Simulation;
using ECS.Components;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UIElements;

namespace Data
{
    [CreateAssetMenu(fileName = "ColorProfile", menuName = "CatharticColors/ColorProfile")]
    public class ColorProfile : ScriptableObject
    {
        [Header("UI and background")]
        [SerializeField]
        private Color backgroundColor = Color.lightGray;
        [SerializeField]
        private Color gridBackgroundColor = Color.darkGray;
        [SerializeField]
        private VisualTreeAsset uiTreeAsset = null;

        [System.Serializable]
        public struct BlockColorMapping
        {
            public BlockColor blockColor;
            public Color renderColor;
            public string displayName;
        }

        // CC-075: one profile holds both palette maps (ADR-013); the Scheme set at run time says which one is read.
        [Header("Block Color Mappings")]
        [SerializeField] private BlockColorMapping[] paintMappings = new BlockColorMapping[]
        {
            new BlockColorMapping { blockColor = BlockColor.None, renderColor = Color.clear, displayName = "" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryA, renderColor = new Color(1f, 0.12f, 0.18f, 1f), displayName = "Red" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryB, renderColor = new Color(1f, 0.95f, 0.35f, 1f), displayName = "Yellow" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryC, renderColor = new Color(0.15f, 0.35f, 1f, 1f), displayName = "Blue" },
            new BlockColorMapping { blockColor = BlockColor.MixAB, renderColor = new Color(1f, 0.42f, 0f, 1f), displayName = "Orange" },
            new BlockColorMapping { blockColor = BlockColor.MixAC, renderColor = new Color(0.62f, 0.2f, 1f, 1f), displayName = "Purple" },
            new BlockColorMapping { blockColor = BlockColor.MixBC, renderColor = new Color(0.1f, 0.85f, 0.35f, 1f), displayName = "Green" },
            new BlockColorMapping { blockColor = BlockColor.All, renderColor = Color.white, displayName = "Rainbow" }
        };

        // The pre-CC-075 map: the old "colorMappings" field held these colours, by number.
        [FormerlySerializedAs("colorMappings")]
        [SerializeField] private BlockColorMapping[] lightMappings = new BlockColorMapping[]
        {
            new BlockColorMapping { blockColor = BlockColor.None, renderColor = Color.clear, displayName = "" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryA, renderColor = Color.red, displayName = "Red" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryB, renderColor = Color.green, displayName = "Green" },
            new BlockColorMapping { blockColor = BlockColor.PrimaryC, renderColor = Color.blue, displayName = "Blue" },
            new BlockColorMapping { blockColor = BlockColor.MixAB, renderColor = Color.yellow, displayName = "Yellow" },
            new BlockColorMapping { blockColor = BlockColor.MixAC, renderColor = Color.magenta, displayName = "Magenta" },
            new BlockColorMapping { blockColor = BlockColor.MixBC, renderColor = Color.cyan, displayName = "Cyan" },
            new BlockColorMapping { blockColor = BlockColor.All, renderColor = Color.white, displayName = "Rainbow" }
        };

        /// <summary>
        /// Get the background colors for grid cells
        /// </summary>
        public Color BackgroundColor => backgroundColor;
        public Color GridBackgroundColor => gridBackgroundColor;
        public VisualTreeAsset UITreeAsset => uiTreeAsset;

        /// <summary>
        /// Which palette map <see cref="GetColor(BlockColor)"/> and <see cref="GetName(BlockColor)"/> read. Runtime only
        /// (not serialized); <see cref="GameManager"/> sets it from the colour scheme setting.
        /// </summary>
        public ColorScheme Scheme { get; set; } = ColorScheme.Paint;

        BlockColorMapping[] MapFor(ColorScheme scheme) => scheme == ColorScheme.Light ? lightMappings : paintMappings;

        /// <summary>
        /// Get the Unity Color for a given BlockColor in the active scheme
        /// </summary>
        public Color GetColor(BlockColor blockColor) => GetColor(blockColor, Scheme);

        /// <summary>
        /// Get the Unity Color for a given BlockColor in the given scheme
        /// </summary>
        public Color GetColor(BlockColor blockColor, ColorScheme scheme)
        {
            foreach (var mapping in MapFor(scheme))
            {
                if (mapping.blockColor == blockColor)
                {
                    return mapping.renderColor;
                }
            }

            Debug.LogWarning($"No color mapping found for BlockColor.{blockColor}, returning white");
            return Color.white;
        }

        /// <summary>
        /// The colour's name in the active scheme ("Orange", "Rainbow"); empty for None
        /// </summary>
        public string GetName(BlockColor blockColor) => GetName(blockColor, Scheme);

        /// <summary>
        /// The colour's name in the given scheme; empty for None
        /// </summary>
        public string GetName(BlockColor blockColor, ColorScheme scheme)
        {
            foreach (var mapping in MapFor(scheme))
            {
                if (mapping.blockColor == blockColor)
                {
                    return mapping.displayName ?? "";
                }
            }

            Debug.LogWarning($"No color mapping found for BlockColor.{blockColor}, returning an empty name");
            return "";
        }

        /// <summary>
        /// Validate that all BlockColor enum values have mappings, and every colour but None a name, in both maps
        /// </summary>
        private void OnValidate()
        {
            Validate(paintMappings, "paint");
            Validate(lightMappings, "light");
        }

        private void Validate(BlockColorMapping[] mappings, string scheme)
        {
            var enumValues = System.Enum.GetValues(typeof(BlockColor));
            foreach (BlockColor blockColor in enumValues)
            {
                bool hasMapping = false;
                foreach (var mapping in mappings)
                {
                    if (mapping.blockColor != blockColor)
                        continue;

                    hasMapping = true;
                    if (blockColor != BlockColor.None && string.IsNullOrEmpty(mapping.displayName))
                    {
                        Debug.LogWarning($"Missing name for BlockColor.{blockColor} in the {scheme} mappings of {name}");
                    }
                    break;
                }

                if (!hasMapping)
                {
                    Debug.LogWarning($"Missing {scheme} color mapping for BlockColor.{blockColor} in {name}");
                }
            }
        }
    }
}
