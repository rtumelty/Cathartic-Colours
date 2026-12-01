// CC-018 (ADR-008): the whole grid as one quad. Lines are drawn in the gaps between cells and round the
// border, in world units, with an exponential glow round each line. Additive, so the glow lights up whatever
// is behind it; it reads the depth buffer, so tiles in front hide it. Line brightness is HDR for Bloom.
Shader "CatharticColours/NeonGrid"
{
    Properties
    {
        [HDR] _LineColor("Line colour", Color) = (0.2, 0.6, 1.5, 1)
        _LineWidth("Line width (world units)", Float) = 0.03
        _GlowWidth("Glow falloff (world units)", Float) = 0.07
        _GlowStrength("Glow strength", Float) = 0.35
        _CellFill("Cell fill colour", Color) = (0.02, 0.03, 0.06, 1)
        _Pitch("Cell pitch (cell size + spacing)", Float) = 1.1
        _Cells("Cells (width, height)", Vector) = (4, 4, 0, 0)
        _Origin("Lower-left corner of the grid lines (world)", Vector) = (-0.55, -0.55, 0, 0)
        _Intensity("Overall intensity", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Grid"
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
                half4 _LineColor;
                float _LineWidth;
                float _GlowWidth;
                half _GlowStrength;
                half4 _CellFill;
                float _Pitch;
                float4 _Cells;
                float4 _Origin;
                half _Intensity;
            CBUFFER_END

            // CC-018.6: up to four ripples of light running along the lines, set from GameRenderer (no per-frame work in
            // the shader beyond a short loop). A: centre in grid units, start time (_NeonTime), reach in cells.
            // B: strength (multiple of the line brightness), seconds, width of the front in cells. Strength 0 = unused.
            float4 _RippleA[4];
            float4 _RippleB[4];
            float _NeonTime; // set globally each frame by the tile pool

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS.xy;
                return output;
            }

            // Distance (world units) to the nearest grid line segment along one axis family.
            float LineDistance(float along, float across, float countAlong, float countAcross)
            {
                // 'across' picks the line (lines at integers 0..countAcross); 'along' runs along it (0..countAlong).
                float nearest = clamp(round(across), 0.0, countAcross);
                float dAcross = abs(across - nearest);
                float dAlong = max(0.0, max(-along, along - countAlong));
                return length(float2(dAcross, dAlong)) * _Pitch;
            }

            // Extra brightness of the lines at grid position p from every running ripple: a bright front that travels
            // outward at an even speed to its reach, dimming as it goes.
            half RippleBoost(float2 p)
            {
                half boost = 0.0h;
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float t = (_NeonTime - _RippleA[i].z) / max(_RippleB[i].y, 1e-3);
                    float live = (t >= 0.0 && t < 1.0) ? 1.0 : 0.0;
                    float front = t * _RippleA[i].w;
                    float offset = (length(p - _RippleA[i].xy) - front) / max(_RippleB[i].z, 1e-3);
                    float fade = (1.0 - saturate(t)) * (1.0 - saturate(t));
                    boost += (half)(exp(-offset * offset) * fade * live * _RippleB[i].x);
                }
                return boost;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = (input.positionWS - _Origin.xy) / _Pitch; // grid units; lines at whole numbers
                float dVertical = LineDistance(p.y, p.x, _Cells.y, _Cells.x);
                float dHorizontal = LineDistance(p.x, p.y, _Cells.x, _Cells.y);
                float d = min(dVertical, dHorizontal);

                float aa = max(fwidth(d), 1e-4);
                float halfWidth = _LineWidth * 0.5;
                half line_ = 1.0h - smoothstep(halfWidth - aa, halfWidth + aa, d);
                half glow = exp(-max(d - halfWidth, 0.0) / _GlowWidth) * _GlowStrength;

                bool inside = all(p >= 0.0) && all(p <= _Cells.xy);
                half3 fill = inside ? _CellFill.rgb : 0;

                return half4(((line_ + glow) * (1.0h + RippleBoost(p)) * _LineColor.rgb + fill) * _Intensity, 1.0h);
            }
            ENDHLSL
        }
    }
}
