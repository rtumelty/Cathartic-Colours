// CC-075.3: the candidate paint palettes and the colour-distance check both palette tests use. Test data only: the
// shipped colours live in DefaultColorProfile.asset, and the pick between candidates is Ronan's after the phone sheet.
using System;
using System.Collections.Generic;
using Simulation;
using UnityEngine;

namespace TestSupport
{
    public static class PaintPalettes
    {
        /// <summary>The smallest OKLab distance allowed between any two of Red, Yellow, Blue, Orange, Purple and Green.</summary>
        public const float MinDistance = 0.10f;

        /// <summary>The six colours that are compared (Rainbow is drawn by a shader; None is empty).</summary>
        public static readonly BlockColor[] Compared =
        {
            BlockColor.PrimaryA, BlockColor.PrimaryB, BlockColor.MixAB, BlockColor.PrimaryC, BlockColor.MixAC, BlockColor.MixBC
        };

        public sealed class Candidate
        {
            public readonly string Name;
            public readonly Dictionary<BlockColor, Color> Colours;
            public Candidate(string name, Dictionary<BlockColor, Color> colours) { Name = name; Colours = colours; }
            public override string ToString() => Name;
        }

        static Dictionary<BlockColor, Color> Make(Color red, Color yellow, Color orange, Color blue, Color purple, Color green) =>
            new Dictionary<BlockColor, Color>
            {
                { BlockColor.PrimaryA, red }, { BlockColor.PrimaryB, yellow }, { BlockColor.MixAB, orange },
                { BlockColor.PrimaryC, blue }, { BlockColor.MixAC, purple }, { BlockColor.MixBC, green }
            };

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        /// <summary>A: the baseline paint set.</summary>
        public static Candidate A => new Candidate("A", Make(C(1f, 0.12f, 0.18f), C(1f, 0.88f, 0.1f), C(1f, 0.48f, 0.05f),
            C(0.15f, 0.35f, 1f), C(0.62f, 0.2f, 1f), C(0.15f, 1f, 0.3f)));

        /// <summary>B: orange towards amber, red towards crimson.</summary>
        public static Candidate B => new Candidate("B", Make(C(1f, 0.08f, 0.32f), C(1f, 0.88f, 0.1f), C(1f, 0.58f, 0f),
            C(0.15f, 0.35f, 1f), C(0.62f, 0.2f, 1f), C(0.15f, 1f, 0.3f)));

        /// <summary>C: paler lemon yellow, deeper green, redder orange.</summary>
        public static Candidate Cc => new Candidate("C", Make(C(1f, 0.12f, 0.18f), C(1f, 0.95f, 0.35f), C(1f, 0.42f, 0f),
            C(0.15f, 0.35f, 1f), C(0.62f, 0.2f, 1f), C(0.1f, 0.85f, 0.35f)));

        public static IEnumerable<Candidate> All() { yield return A; yield return B; yield return Cc; }

        /// <summary>The candidate as the JSON that ColorProfile's serialized mappings take (JsonUtility.FromJsonOverwrite).</summary>
        public static string MappingsJson(Candidate candidate)
        {
            var sb = new System.Text.StringBuilder("{\"paintMappings\":[");
            sb.Append("{\"blockColor\":0,\"renderColor\":{\"r\":0,\"g\":0,\"b\":0,\"a\":0}}");
            foreach (var colour in Compared)
            {
                var c = candidate.Colours[colour];
                sb.Append(",{\"blockColor\":").Append((int)colour).Append(",\"renderColor\":{\"r\":")
                  .Append(c.r.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(",\"g\":")
                  .Append(c.g.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(",\"b\":")
                  .Append(c.b.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(",\"a\":1}}");
            }
            sb.Append(",{\"blockColor\":7,\"renderColor\":{\"r\":1,\"g\":1,\"b\":1,\"a\":1}}]}");
            return sb.ToString();
        }

        // ---------------------------------------------------------------- OKLab (Bjorn Ottosson's published matrices)

        static double ToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        /// <summary>Converts a gamma-encoded sRGB colour to OKLab (L, a, b).</summary>
        public static (double L, double a, double b) ToOkLab(Color colour)
        {
            double r = ToLinear(colour.r), g = ToLinear(colour.g), b = ToLinear(colour.b);
            double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
            double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
            double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
            return (0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
                    1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
                    0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
        }

        /// <summary>Euclidean distance between two colours in OKLab.</summary>
        public static double Distance(Color x, Color y)
        {
            var p = ToOkLab(x);
            var q = ToOkLab(y);
            double dl = p.L - q.L, da = p.a - q.a, db = p.b - q.b;
            return Math.Sqrt(dl * dl + da * da + db * db);
        }

        /// <summary>The closest pair among the six compared colours, given a lookup from block colour to render colour.</summary>
        public static (BlockColor First, BlockColor Second, double Distance) ClosestPair(Func<BlockColor, Color> colourOf)
        {
            var best = (First: BlockColor.None, Second: BlockColor.None, Distance: double.MaxValue);
            for (int i = 0; i < Compared.Length; i++)
                for (int j = i + 1; j < Compared.Length; j++)
                {
                    double d = Distance(colourOf(Compared[i]), colourOf(Compared[j]));
                    if (d < best.Distance)
                        best = (Compared[i], Compared[j], d);
                }
            return best;
        }
    }
}
