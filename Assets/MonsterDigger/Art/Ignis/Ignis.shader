Shader "Monster Digger/Ignis"
{
    Properties
    {
        _Ash("Volcanic ash", 2D) = "white" {}
        _Rock("Basalt", 2D) = "white" {}
        _Temple("Paving", 2D) = "white" {}
        [Toggle(_LAVA)] _Flow("Lava", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _LAVA
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Ash); SAMPLER(sampler_Ash);
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock);
            TEXTURE2D(_Temple); SAMPLER(sampler_Temple);
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 world : TEXCOORD0;
                half4 fields : COLOR;
            };
            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.position=TransformObjectToHClip(position);
                o.world=TransformObjectToWorld(position).xz;
                o.fields=color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.world;
                #ifdef _LAVA
                    float2 uv=(p+1.6*sin(p.yx*.29)+2.4*sin(p*.17))/9+_Time.y*float2(.009,.014);
                    uv+=.043*sin(uv.yx*6+_Time.y*.52);
                    half3 lava=SAMPLE_TEXTURE2D(_Ash,sampler_Ash,uv).rgb;
                    return half4(lava*half3(1.13,1.04,.92),1);
                #else
                    float2 q=p+.15*sin(p.yx*1.6);
                    half3 ash=SAMPLE_TEXTURE2D(_Ash,sampler_Ash,q/5.5).rgb;
                    half3 basalt=SAMPLE_TEXTURE2D(_Rock,sampler_Rock,float2(q.x-q.y*.25,q.y+q.x*.25)/4.3).rgb;
                    half3 paving=SAMPLE_TEXTURE2D(_Temple,sampler_Temple,p/5).rgb;
                    ash*=lerp(half3(1,1,1),half3(1.05,1.32,.93),i.fields.a);
                    half3 ground=lerp(ash,basalt,i.fields.r*.85);
                    return half4(lerp(ground,paving,i.fields.g)*lerp(1,.69,i.fields.b),1);
                #endif
            }
            ENDHLSL
        }
    }
}
