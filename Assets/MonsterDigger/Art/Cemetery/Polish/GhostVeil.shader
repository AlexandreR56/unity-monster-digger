Shader "Monster Digger/Ghost Veil"
{
    Properties { _BaseMap ("Painted albedo", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half2 veil : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.uv = uv;
                float3 eye = GetWorldSpaceNormalizeViewDir(TransformObjectToWorld(position));
                half edge = 1 - saturate(dot(TransformObjectToWorldNormal(normal), eye));
                output.veil = half2(edge * edge, .96h + .04h * sin(_Time.y * 2.1 + GetObjectToWorldMatrix()._m03));
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half3 tint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half luminance = dot(tint, half3(.2126,.7152,.0722));
                half3 veil = lerp(half3(.57,.48,.78), half3(.98,.96,1), luminance);
                // Keep dark facial details legible through the translucent cloth.
                half cloth = smoothstep(.025h, .32h, luminance);
                half3 paint = lerp(half3(.09h,.055h,.19h), veil + input.veil.x * .15h, cloth);
                return half4(paint, lerp(.95h, .54h + input.veil.x * .20h, cloth) * input.veil.y);
            }
            ENDHLSL
        }
    }
}
