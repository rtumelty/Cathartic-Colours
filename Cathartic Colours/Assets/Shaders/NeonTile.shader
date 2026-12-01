// CC-018 (ADR-008): the tile shader. Lit by URP's main (directional) light, so the bevel catches highlights,
// plus an HDR emission that URP Bloom turns into glow. The mesh's vertex colour red marks the bevel (1) and
// sides (0.6), which glow more than the face (0): a neon edge.
// Per-tile values (colour, glow, flash, pulse) come from a MaterialPropertyBlock.
Shader "CatharticColours/NeonTile"
{
    Properties
    {
        [MainColor] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        _BodyTint("Body: share of the colour that is lit", Range(0, 1)) = 0.45
        _FaceGlow("Face glow (emission multiplier)", Float) = 0.8
        _EdgeGlow("Bevel and side glow (emission multiplier)", Float) = 3
        _Smoothness("Smoothness", Range(0, 1)) = 0.75
        _Specular("Specular strength", Float) = 0.6
        _Ambient("Ambient light", Range(0, 1)) = 0.15
        _Flash("Flash (adds white emission)", Float) = 0
        _Brightness("Overall brightness", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _BodyTint;
            half _FaceGlow;
            half _EdgeGlow;
            half _Smoothness;
            half _Specular;
            half _Ambient;
            half _Flash;
            half _Brightness;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half edge : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.edge = input.color.r;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light light = GetMainLight();

                half diffuse = saturate(dot(normal, light.direction));
                half3 halfway = normalize(light.direction + view);
                half shininess = exp2(10.0h * _Smoothness + 1.0h);
                half specular = pow(saturate(dot(normal, halfway)), shininess) * _Specular;

                half3 body = _BaseColor.rgb * _BodyTint;
                half3 lit = body * (diffuse * light.color + _Ambient) + specular * light.color;

                half edge = input.edge;
                half3 emission = _BaseColor.rgb * lerp(_FaceGlow, _EdgeGlow, edge) + _Flash;

                return half4((lit + emission) * _Brightness, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half Frag(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
