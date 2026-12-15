Shader "Monster Digger/Swamp Surface"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-35" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 world : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position);
                output.world = TransformObjectToWorld(position).xz;
                output.color = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 worldXZ = input.world;
                half shore = input.color.a;
                half wave = sin(2.7 * worldXZ.y + 1.4 * sin(worldXZ.x * 1.07 - _Time.y * .79) + .89 * _Time.y);
                half chop = sin(worldXZ.x * 2.9 + worldXZ.y * .56 - _Time.y * .65);
                half streak = smoothstep(.62, .99, wave) * saturate(chop + .42);
                half3 color = lerp(half3(.055,.20,.18), half3(.083,.31,.23), streak + .14 * chop);
                color += half3(.45,.22,.025) * input.color.r * (.39 + .32 * wave);
                color += half3(.13,.25,.08) * (smoothstep(.06,.22,shore) - smoothstep(.22,.62,shore));
                return half4(color, shore * (.77 + streak * .07));
            }
            ENDHLSL
        }
    }
}
