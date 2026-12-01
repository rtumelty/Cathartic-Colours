// CC-018 (ADR-008): a soft additive glow on a quad, used as the contact glow behind each tile (instead of
// real-time shadows) and later for flashes and shockwave rings. UV (0..1) across the quad; the glow falls off
// radially from a solid core, so it reads as light spilling round the tile rather than a coloured pad.
Shader "CatharticColours/NeonHalo"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _Strength("Strength", Float) = 0.6
        _Inner("Radius of the solid core (0..1 of the quad)", Range(0, 1)) = 0.45
        _Falloff("Falloff power", Float) = 2.5
        _Ring("Ring (0 filled, 1 thin ring)", Range(0, 1)) = 0
        _Brightness("Overall brightness (the game-over dim)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }

        Pass
        {
            Name "Halo"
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
                half _Strength;
                half _Inner;
                half _Falloff;
                half _Ring;
                half _Brightness;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = length(input.uv * 2.0 - 1.0);                // 0 at the centre, 1 at the quad's edge
                float d = saturate((r - _Inner) / max(1.0 - _Inner, 1e-3)); // 0 inside the core, 1 at the edge
                half filled = pow(1.0 - d, _Falloff);
                // Ring: brightest at the core's edge, fading both ways.
                half ring = pow(saturate(1.0 - abs(r - _Inner) / max(1.0 - _Inner, 1e-3)), _Falloff * 2.0);
                half a = lerp(filled, ring, _Ring);
                return half4(_BaseColor.rgb * a * _Strength * _Brightness, 1.0h);
            }
            ENDHLSL
        }
    }
}
