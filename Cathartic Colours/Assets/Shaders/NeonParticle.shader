// CC-018.6: the merge burst's particles. Additive and unlit, so they glow and add to the board; the colour comes from
// the particle (vertex colour, faded by its alpha over the particle's life) times an HDR intensity, so Bloom picks
// them up. They draw in the particle system's mesh mode, one flat mesh of a tile's outline per particle.
Shader "CatharticColours/NeonParticle"
{
    Properties
    {
        _Intensity("Intensity (HDR)", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }

        Pass
        {
            Name "Particle"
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
                half _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(input.color.rgb * input.color.a * _Intensity, 1.0h);
            }
            ENDHLSL
        }
    }
}
