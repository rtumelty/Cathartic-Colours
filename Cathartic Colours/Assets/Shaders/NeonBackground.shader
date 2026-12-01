// CC-018 (ADR-008): the board's backdrop, a full-screen quad behind everything. A deep vertical gradient
// with a faint vignette. Opaque and drawn first, so it replaces the camera's clear colour.
Shader "CatharticColours/NeonBackground"
{
    Properties
    {
        _TopColor("Top colour", Color) = (0.03, 0.02, 0.08, 1)
        _BottomColor("Bottom colour", Color) = (0.0, 0.01, 0.03, 1)
        _Vignette("Vignette strength", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }

        Pass
        {
            Name "Background"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _BottomColor;
                half _Vignette;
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
                half3 colour = lerp(_BottomColor.rgb, _TopColor.rgb, input.uv.y);
                float2 c = input.uv * 2.0 - 1.0;
                half vignette = 1.0h - _Vignette * saturate(dot(c, c) * 0.5h);
                return half4(colour * vignette, 1.0h);
            }
            ENDHLSL
        }
    }
}
