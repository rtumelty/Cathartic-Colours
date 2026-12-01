// CC-018.1 (ADR-008): candidate looks for the next-spawn indicator, drawn procedurally on a cell-sized quad.
// The indicator shows the incoming tile: its silhouette (a polygon passed in _Verts, the same outline as the
// tile mesh) in its colour. Additive and HDR, so Bloom makes it glow. _Style picks the approach; the script
// drives _AnimTime (idle loop) and _Appear (0 to 1 over the reveal after a move).
//   0 Brackets: corner brackets round the cell with a faint ghost of the tile; brackets snap in on reveal.
//   1 Marching dashes: the tile's outline as dashes running round it; the outline draws itself on.
//   2 Ping: a dim, flat copy of the incoming tile at its own size and style (_CoreSize, _CoreStyle), sending
//     out rings in its shape that never stand still; a large ring bursts out on reveal. The rings are what
//     no real tile has, so even a still frame can't be read as a tile (Ronan, 2026-12-01).
//   3 Hazard stripes: the tile's shape filled with scrolling stripes and outlined; it wipes in.
//   4 Hologram: a flickering, scanlined ghost of the tile; it scans in from the top.
Shader "CatharticColours/NeonIndicator"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Intensity("Intensity (HDR)", Float) = 2.5
        _Style("Style", Float) = 0
        _AnimTime("Animation time (seconds, from the script)", Float) = 0
        _Appear("Reveal progress (0 to 1)", Range(0, 1)) = 1
        _ShapeScale("Shape size (fraction of the cell)", Float) = 0.62
        _Width("Line width (fraction of the cell)", Float) = 0.025
        _VertCount("Outline point count", Float) = 4
        _CoreSize("Ping: incoming tile size (fraction of the cell)", Float) = 0.52
        _CoreStyle("Ping: incoming tile style (0 solid, 1 outline, 2 lit)", Float) = 0
        _QuadScale("Quad size in cells (rings may spread past the cell)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Indicator"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Intensity;
                float _Style;
                float _AnimTime;
                float _Appear;
                float _ShapeScale;
                float _Width;
                float _VertCount;
                float _CoreSize;
                float _CoreStyle;
                float _QuadScale;
            CBUFFER_END
            // The tile outline (TileOutlines, unit cell -0.5..0.5), set per indicator by a MaterialPropertyBlock.
            float4 _Verts[48];

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            // Signed distance to the outline polygon (negative inside), in the outline's own units.
            float ShapeDistance(float2 p)
            {
                int n = (int)_VertCount;
                float d = dot(p - _Verts[0].xy, p - _Verts[0].xy);
                float s = 1.0;
                for (int i = 0, j = n - 1; i < 48; j = i, i++)
                {
                    if (i >= n) break;
                    float2 vi = _Verts[i].xy, vj = _Verts[j].xy;
                    float2 e = vj - vi, w = p - vi;
                    float2 b = w - e * saturate(dot(w, e) / dot(e, e));
                    d = min(d, dot(b, b));
                    bool c1 = p.y >= vi.y, c2 = p.y < vj.y, c3 = e.x * w.y > e.y * w.x;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * sqrt(d);
            }

            // Distance to the tile shape drawn at 'scale' of the cell, in cell units (cell = -0.5..0.5).
            float Shape(float2 cell, float scale) { return ShapeDistance(cell / scale) * scale; }

            // Pixel size in cell units, worked out once in Frag before any branch: screen-space derivatives inside
            // branches are undefined on some GPUs (it drew the dashes as a sunburst on the S23's Adreno).
            static float gPixel;

            float Line(float d, float w)
            {
                float aa = gPixel;
                float core = 1.0 - smoothstep(w - aa, w + aa, d);
                return core + exp(-max(d - w, 0.0) / w) * 0.3;
            }

            float Fill(float d)
            {
                float aa = gPixel;
                return 1.0 - smoothstep(-aa, aa, d);
            }

            float EaseOutBack(float t)
            {
                float c1 = 1.70158, c3 = c1 + 1.0;
                t = saturate(t);
                return 1.0 + c3 * pow(t - 1.0, 3.0) + c1 * pow(t - 1.0, 2.0);
            }

            float Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float Pulse(float t) { return 0.8 + 0.2 * sin(t * 6.2832 * 0.9); }

            float Brackets(float2 c, float t, float appear)
            {
                float scale = lerp(1.7, 1.0, EaseOutBack(appear));
                float breathe = 1.0 - 0.04 * (0.5 + 0.5 * sin(t * 6.2832 * 0.9));
                float r = 0.42 * scale * breathe;
                float2 q = abs(c);
                float d = abs(max(q.x, q.y) - r);
                float corner = smoothstep(r * 0.5, r * 0.6, min(q.x, q.y));
                float brackets = Line(d, _Width) * corner * saturate(appear * 4.0);
                float ghost = Fill(Shape(c, _ShapeScale)) * 0.22 * Pulse(t) * appear;
                return brackets + ghost;
            }

            float Dashes(float2 c, float t, float appear)
            {
                float d = abs(Shape(c, _ShapeScale));
                // The dash pattern is an angle mask, so it must only apply close to the outline: unmasked by
                // distance it slices the line's glow into wedges that Bloom turns into a starburst.
                float near = 1.0 - smoothstep(_Width * 1.2, _Width * 2.5, d);
                float a = atan2(c.y, c.x) / 6.2832 + 0.5;
                float f = frac(a * 14.0 - t * 0.7);
                float dash = smoothstep(0.0, 0.08, f) * (1.0 - smoothstep(0.5, 0.58, f));
                float drawn = step(a, appear);
                return Line(d, _Width) * dash * near * drawn * 1.3;
            }

            float Ping(float2 c, float t, float appear)
            {
                // The incoming tile, flat and dimmed, breathing at the indicator rate.
                float d = Shape(c, _CoreSize);
                int coreStyle = (int)round(_CoreStyle);
                float core;
                if (coreStyle == 0) core = Fill(d);                                              // Small: solid
                else if (coreStyle == 1) core = Line(abs(d), _Width) + Fill(d) * 0.12;          // Medium: outline
                else core = Fill(d) * 0.55 + Line(abs(d), _Width) * 0.9;                        // Large: lit, bright edge
                core *= 0.45 + 0.2 * sin(t * 6.2832 * 0.9);

                // Three rings in the tile's shape, always moving out past the cell and fading in and out.
                float rings = 0.0;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float phase = frac(t * 0.55 + k / 3.0);
                    float size = lerp(_CoreSize, 1.45, phase);
                    float envelope = smoothstep(0.0, 0.2, phase) * pow(1.0 - phase, 1.5);
                    rings += Line(abs(Shape(c, size)), _Width * 0.55) * envelope;
                }
                float burst = Line(abs(Shape(c, lerp(_CoreSize, 2.2, appear))), _Width * 1.2) * (1.0 - appear) * 1.5;
                return core + rings * 0.8 * appear + burst;
            }

            float Hazard(float2 c, float t, float appear)
            {
                float d = Shape(c, _ShapeScale);
                float s = frac((c.x + c.y) * 5.0 - t * 0.5);
                float stripe = smoothstep(0.45, 0.5, s) * (1.0 - smoothstep(0.95, 1.0, s)) * Fill(d) * 0.45;
                float edge = Line(abs(d), _Width);
                float wipe = step((c.x + c.y) * 0.5 + 0.5, appear);
                return (edge + stripe) * wipe;
            }

            float Hologram(float2 c, float t, float appear)
            {
                float d = Shape(c, _ShapeScale);
                float scan = 0.55 + 0.45 * sin(c.y * 80.0 - t * 9.0);
                float flicker = 0.75 + 0.25 * Hash(floor(t * 14.0));
                float front = 0.5 - appear;                     // the scan line moves down the cell
                float revealed = step(front, c.y);
                float scanLine = Line(abs(c.y - front), 0.01) * step(appear, 0.999) * step(abs(c.x), 0.45);
                return (Fill(d) * 0.4 * scan + Line(abs(d), _Width * 0.7)) * flicker * revealed + scanLine;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 c = (input.uv - 0.5) * _QuadScale;      // cell units; -0.5..0.5 is the indicator's own cell
                gPixel = max(length(fwidth(c)), 1e-4);
                float t = _AnimTime;
                float appear = saturate(_Appear);
                int style = (int)round(_Style);
                float v;
                if (style == 0) v = Brackets(c, t, appear);
                else if (style == 1) v = Dashes(c, t, appear);
                else if (style == 2) v = Ping(c, t, appear);
                else if (style == 3) v = Hazard(c, t, appear);
                else v = Hologram(c, t, appear);

                float flash = 1.0 + (1.0 - appear) * 1.5;
                return half4(_BaseColor.rgb * v * _Intensity * flash, 1.0h);
            }
            ENDHLSL
        }
    }
}
