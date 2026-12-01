// CC-018.3 (ADR-008): the game's next-spawn indicator, the size-aware "ping". It is drawn on a quad a little
// wider than a cell: a dim, flat copy of the incoming tile (its outline in _Verts, its size in _CoreSize and
// its style in _CoreStyle) breathing at _PulseHz, with three rings in the same shape that keep spreading out
// to _Reach and fading. The rings are what no real tile has, so the indicator is never mistaken for a tile.
// When the indicator moves to a new cell a bright ring bursts out and the whole thing flashes for
// _RevealSeconds, measured from _RevealStart.
// Additive and HDR, so Bloom makes it glow. Time is the global _NeonTime, set once per frame by the renderer,
// so nothing is animated per tile on the CPU. Look-dev candidates for the other styles stay in NeonIndicator.
Shader "CatharticColours/NeonPing"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (0.7, 0.75, 0.8, 1)
        _Intensity("Intensity (HDR)", Float) = 2.5
        _RevealStart("Time the indicator was revealed (seconds, from the script)", Float) = -100
        _RevealSeconds("Reveal duration (seconds)", Float) = 0.35
        _PulseHz("Breathing rate (Hz)", Float) = 0.9
        _RingSpeed("Rings: cycles per second", Float) = 0.55
        _Reach("Rings: how far they spread (cells)", Float) = 1.45
        _Width("Line width (fraction of the cell)", Float) = 0.025
        _VertCount("Outline point count", Float) = 4
        _CoreSize("Incoming tile size (fraction of the cell)", Float) = 0.52
        _CoreStyle("Incoming tile style (0 solid, 1 outline, 2 lit)", Float) = 0
        _QuadScale("Quad size in cells (rings may spread past the cell)", Float) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Ping"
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
                float _RevealStart;
                float _RevealSeconds;
                float _PulseHz;
                float _RingSpeed;
                float _Reach;
                float _Width;
                float _VertCount;
                float _CoreSize;
                float _CoreStyle;
                float _QuadScale;
            CBUFFER_END
            // Seconds of game time, one value for every NeonPing and NeonTile (set globally each frame).
            float _NeonTime;
            #include "NeonShapes.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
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
                core *= 0.45 + 0.2 * sin(t * 6.2832 * _PulseHz);

                // Three rings in the tile's shape, always moving out past the cell and fading in and out.
                float rings = 0.0;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float phase = frac(t * _RingSpeed + k / 3.0);
                    float size = lerp(_CoreSize, _Reach, phase);
                    float envelope = smoothstep(0.0, 0.2, phase) * pow(1.0 - phase, 1.5);
                    rings += Line(abs(Shape(c, size)), _Width * 0.55) * envelope;
                }
                float burst = Line(abs(Shape(c, lerp(_CoreSize, 2.2, appear))), _Width * 1.2) * (1.0 - appear) * 1.5;
                return core + rings * 0.8 * appear + burst;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 c = (input.uv - 0.5) * _QuadScale;      // cell units; -0.5..0.5 is the indicator's own cell
                gPixel = max(length(fwidth(c)), 1e-4);
                float t = _NeonTime;
                float appear = saturate((t - _RevealStart) / max(_RevealSeconds, 1e-3));
                float v = Ping(c, t, appear);
                float flash = 1.0 + (1.0 - appear) * 1.5;
                return half4(_BaseColor.rgb * v * _Intensity * flash, 1.0h);
            }
            ENDHLSL
        }
    }
}
