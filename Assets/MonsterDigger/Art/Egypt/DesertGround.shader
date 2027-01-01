Shader "Monster Digger/Desert Ground"
{
    Properties
    {
        _Sand ("Sand", 2D) = "white" {}
        _Packed ("Packed sand", 2D) = "white" {}
        _Soil ("Soil", 2D) = "white" {}
        _DayTint ("Daylight RGB (linear)", Vector) = (.82,.85,.82,1)
        _SkyFill ("Sky fill RGB (linear)", Vector) = (.024,.022,.021,0)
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
            TEXTURE2D(_Sand); SAMPLER(sampler_Sand);
            TEXTURE2D(_Packed); SAMPLER(sampler_Packed);
            TEXTURE2D(_Soil); SAMPLER(sampler_Soil);
            CBUFFER_START(UnityPerMaterial)
                half4 _DayTint;
                half4 _SkyFill;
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
                half3 sand = SAMPLE_TEXTURE2D(_Sand, sampler_Sand, uv).rgb;
                half3 packed = SAMPLE_TEXTURE2D(_Packed, sampler_Packed, uv * .85 + float2(.23, .42)).rgb;
                half3 soil = SAMPLE_TEXTURE2D(_Soil, sampler_Soil, uv * 1.07 + float2(.73, .18)).rgb;
                // Patches of blown sand soften the edges of the worn sandstone.
                half tread = smoothstep(.14h,.9h,input.blend.r + (packed.r - sand.r) * .43h);
                half3 ground = lerp(sand, packed * half3(1.2h,.91h,.68h), tread);
                ground = lerp(ground, soil, input.blend.g);
                ground *= lerp(.75h, 1.05h, input.blend.b);
                // Vertex alpha marks pools of lantern light painted into the ground mesh.
                half3 daylight = ground * _DayTint.rgb + _SkyFill.rgb;
                return half4(daylight + input.blend.a * half3(.067,.041,.013), 1);
            }
            ENDHLSL
        }
    }
}
