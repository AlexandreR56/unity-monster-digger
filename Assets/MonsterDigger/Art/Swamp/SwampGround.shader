Shader "Monster Digger/Swamp Ground"
{
    Properties
    {
        _Mud ("Mud", 2D) = "white" {}
        _WetBank ("Wet bank", 2D) = "white" {}
        _Reeds ("Overgrown ground", 2D) = "white" {}
        _Stones ("Stones and wood", 2D) = "white" {}
        _TileSize ("Tile width in metres", Float) = 3.4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mud); SAMPLER(sampler_Mud);
            TEXTURE2D(_WetBank); SAMPLER(sampler_WetBank);
            TEXTURE2D(_Reeds); SAMPLER(sampler_Reeds);
            TEXTURE2D(_Stones); SAMPLER(sampler_Stones);
            CBUFFER_START(UnityPerMaterial)
                float _TileSize;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 blend : COLOR;
            };

            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = TransformObjectToWorld(position).xz / max(_TileSize, .01);
                output.blend = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                half3 mud = SAMPLE_TEXTURE2D(_Mud, sampler_Mud, uv).rgb;
                half3 wet = SAMPLE_TEXTURE2D(_WetBank, sampler_WetBank, uv * .85 + float2(.23, .42)).rgb;
                half3 growth = SAMPLE_TEXTURE2D(_Reeds, sampler_Reeds, uv * 1.07 + float2(.73, .18)).rgb;
                half3 stone = SAMPLE_TEXTURE2D(_Stones, sampler_Stones, uv * 1.14).rgb;
                half3 ground = lerp(mud, wet, input.blend.r);
                ground = lerp(ground, growth, input.blend.g);
                ground = lerp(ground, stone, input.blend.b);
                half3 night = ground * half3(.61, .65, .76) + half3(.022, .018, .035);
                half3 lantern = ground * half3(1.13, .86, .59) + half3(.10, .040, .008);
                return half4(lerp(night, lantern, input.blend.a), 1);
            }
            ENDHLSL
        }
    }
}
