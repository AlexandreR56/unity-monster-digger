Shader "Monster Digger/Assembly Silhouette"
{
    Properties
    {
        _ShapeAtlas ("Fill, outline and glow", 2D) = "black" {}
        _MaskRect ("Atlas rectangle", Vector) = (0, 0, 1, 1)
        _Fill ("Fill color", Color) = (.21, .088, .36, .64)
        _Line ("Outline color", Color) = (.78, .50, 1, 1)
        _Effect ("Glow, breath, depth offset, phase", Vector) = (.4, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_ShapeAtlas);
            SAMPLER(sampler_ShapeAtlas);
            CBUFFER_START(UnityPerMaterial)
                float4 _MaskRect;
                half4 _Fill, _Line, _Effect;
            CBUFFER_END

            struct Varyings
            {
                float4 position : SV_POSITION;
                half2 uv : TEXCOORD0;
                half breathe : TEXCOORD1;
            };

            Varyings Vert(float3 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(vertex);
                // Pull only the replacement outline towards the camera without shifting its projection.
                world = lerp(world, GetCameraPositionWS(), _Effect.z);
                output.position = TransformWorldToHClip(world);
                output.uv = _MaskRect.xy + uv * _MaskRect.zw;
                output.breathe = 1 - _Effect.y * (.5 + .5 * sin(_Time.y * 3 + _Effect.w * .32));
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 mask = SAMPLE_TEXTURE2D(_ShapeAtlas, sampler_ShapeAtlas, input.uv).rgb;
                half fill = mask.r * _Fill.a;
                half outline = saturate(mask.g + mask.b * _Effect.x) * _Line.a * input.breathe;
                return half4(_Line.rgb * outline + _Fill.rgb * fill * (1 - outline), outline + fill * (1 - outline));
            }
            ENDHLSL
        }
    }
}
