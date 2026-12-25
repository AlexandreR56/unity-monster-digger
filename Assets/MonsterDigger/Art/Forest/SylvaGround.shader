Shader "Monster Digger/Sylva Ground"
{
    Properties
    {
        _Clearing("Clearing RGB (linear)", Vector) = (1.03,1.01,.92,1)
        _Shade("Under canopy RGB (linear)", Vector) = (.73,.82,.86,1)
        _Meadow("Mixed moss and earth", 2D) = "white" {}
        _Track("Leaf litter and track", 2D) = "white" {}
        _Thicket("Understory vegetation", 2D) = "white" {}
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
            TEXTURE2D(_Meadow); SAMPLER(sampler_Meadow);
            TEXTURE2D(_Track); SAMPLER(sampler_Track);
            TEXTURE2D(_Thicket); SAMPLER(sampler_Thicket);

            CBUFFER_START(UnityPerMaterial)
                half4 _Clearing;
                half4 _Shade;
            CBUFFER_END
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
            float2 MirrorTile(float2 p) { return 1-abs(frac(p*.5)*2-1); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p=i.world;
                half3 meadow=SAMPLE_TEXTURE2D(_Meadow,sampler_Meadow,MirrorTile(p/4.86)).rgb;
                half3 trail=SAMPLE_TEXTURE2D(_Track,sampler_Track,MirrorTile(float2(.91*p.x-.42*p.y,.42*p.x+.91*p.y)/4.15)).rgb;
                half3 thicket=SAMPLE_TEXTURE2D(_Thicket,sampler_Thicket,MirrorTile(float2(p.x+p.y*.23,p.y-p.x*.27)/4.21)).rgb;
                half3 grass=lerp(meadow*half3(.57,.83,.68),thicket*half3(.39,.76,.62),i.fields.g);
                half breakup=.84h+.16h*sin(p.x*3.1+sin(p.y*1.7))*sin(p.y*2.7+sin(p.x*1.5));
                half3 soil=trail*half3(.93,.81,.62)+half3(.014,.007,.002);
                half3 c=lerp(grass,soil,saturate(i.fields.r*breakup));
                c*=lerp(_Clearing.rgb,_Shade.rgb,i.fields.b);
                c+=half3(.028,.039,.037)+i.fields.a*half3(.068,.036,.009);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
