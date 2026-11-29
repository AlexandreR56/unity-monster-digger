Shader "Brototo/Lighting/Soft Halo"
{
    Properties
    {
        _Radial ("Radial falloff", 2D) = "black" {}
        _HaloTint ("Halo tint and intensity", Vector) = (1, 1, 1, 1)
        _HaloFlicker ("Local flicker", Range(0, .2)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "SoftHalo"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Radial);
            SAMPLER(sampler_Radial);
            CBUFFER_START(UnityPerMaterial)
                half4 _HaloTint;
                half _HaloFlicker;
            CBUFFER_END
            half _BrototoHaloMotion;

            struct Attributes
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
                float4 shape : TEXCOORD1;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                half3 light : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.position);
                if (any(input.shape.xy != 0))
                {
                    float scale = length(TransformObjectToWorldDir(float3(1, 0, 0), false));
                    float4x4 inverseView = UNITY_MATRIX_I_V;
                    world += float3(inverseView[0][0], inverseView[1][0], inverseView[2][0]) * (scale * input.shape.x);
                    world += float3(inverseView[0][1], inverseView[1][1], inverseView[2][1]) * (scale * input.shape.y);
                }

                half intensity = input.color.a * _HaloTint.a;
                half variation = (input.shape.z + _HaloFlicker) * _BrototoHaloMotion;
                if (variation > 0)
                    intensity *= 1 + variation * sin(_Time.y * 5.1 + input.shape.w);
                output.position = TransformWorldToHClip(world);
                output.uv = input.uv;
                output.light = input.color.rgb * _HaloTint.rgb * intensity;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half falloff = SAMPLE_TEXTURE2D(_Radial, sampler_Radial, input.uv).r;
                return half4(input.light * falloff, 0);
            }
            ENDHLSL
        }
    }
}
