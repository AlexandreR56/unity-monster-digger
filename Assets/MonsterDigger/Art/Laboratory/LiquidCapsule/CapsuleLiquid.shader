Shader "Monster Digger/Capsule Liquid"
{
    Properties
    {
        _BaseMap ("Painted albedo", 2D) = "white" {}
        _Activity ("Revival energy", Range(0, 1)) = 0
        _GlassVolume ("World-space capsule center, bottom and height", Vector) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _GlassVolume;
                float _Activity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 normal = normalize(input.normalWS);
                Light moon = GetMainLight();
                half3 body = paint * (max(half3(.32, .32, .35), SampleSH(normal)) +
                    moon.color * saturate(dot(normal, moon.direction)) * .85);

                // The imported glass is opaque and shares the texture with the metal.
                // Restrict the liquid to the pale central glass, preserving metal and its painted seams.
                float height = (input.positionWS.y - _GlassVolume.z) / _GlassVolume.w;
                half glass = smoothstep(.28, .57, paint.g) * smoothstep(.53, .78, paint.g / max(.01, paint.b));
                glass *= smoothstep(.275, .32, height) * (1 - smoothstep(.70, .74, height));

                float2 radial = input.positionWS.xz - _GlassVolume.xy;
                float angle = atan2(radial.x, radial.y);
                float t = _Time.y;
                float level = .60 + .045 * _Activity + (.008 + .012 * _Activity) * sin(angle * 3 + t * 3);
                half fill = 1 - smoothstep(level - .015, level + .008, height);
                half rim = 1 - smoothstep(.006, .018, abs(height - level));
                float lane = angle * 2.23;
                float bead = frac(t * (.20 + .15 * _Activity) + floor(lane) * .357);
                float2 bubble = float2(frac(lane) - .5, (height - (.34 + bead * .33)) * 5.5);
                half bubbles = (1 - smoothstep(.048, .13, length(bubble))) * smoothstep(.02, .14, bead);
                half3 liquid = lerp(half3(.065, .25, .095), half3(.28, .75, .20), smoothstep(.32, .64, height));
                liquid *= .86 + _Activity * .74;
                liquid += (rim * .38 + bubbles * .70 * fill) * half3(.60, 1, .39);
                liquid += paint * .15;
                return half4(lerp(body, liquid, glass * max(fill, rim)), 1);
            }
            ENDHLSL
        }
    }
}
