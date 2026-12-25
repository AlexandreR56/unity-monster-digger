Shader "Monster Digger/Sylva Canopy"
{
    Properties
    {
        _BaseMap("Painted foliage", 2D) = "white" {}
        [MainColor] _BaseColor("Tint and occlusion", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "MonsterDiggerOcclusion"="Dither" }
        Pass
        {
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct Attributes { float4 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 position:SV_POSITION; half3 normal:TEXCOORD0; float2 uv:TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.position=TransformObjectToHClip(v.position.xyz);
                o.normal=TransformObjectToWorldNormal(v.normal);
                o.uv=v.uv;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half4 paint=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);

                float threshold=frac(52.9829189*frac(dot(floor(i.position.xy),float2(.06711056,.00583715))));
                clip(_BaseColor.a-threshold);
                half sun=dot(normalize(i.normal),half3(-.30,.79,-.54))*.5h+.5h;
                half3 tint=lerp(half3(.73,.87,.96),half3(1.31,1.24,.94),sun);
                return half4(paint.rgb*tint*_BaseColor.rgb+half3(.008,.013,.021),1);
            }
            ENDHLSL
        }
    }
}
