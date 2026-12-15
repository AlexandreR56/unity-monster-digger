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
            #pragma shader_feature_local_fragment _MARSH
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

            #if defined(_MARSH)
            // One intermittent gas pocket per cell. The rim expands into a ripple as it bursts.
            half3 GasPocket(half3 water, float2 position, float time)
            {
                float2 grid = position * .46;
                float2 cell = floor(grid);
                float3 seed = frac(float3(cell.xyx) * float3(.1031,.1030,.0973));
                seed += dot(seed, seed.yzx + 33.33);
                float3 random = frac((seed.xxy + seed.yzz) * seed.zyx);
                float age = frac(time * (.18 + .09 * random.y) + random.z);
                float2 p = frac(grid) - (.24 + random.xy * .52);
                p.y *= .84;
                float growth = smoothstep(0,.23,age);
                float pop = smoothstep(.23,.41,age);
                float size = (.032 + .027 * random.x) * growth;
                float radius = length(p);
                float rim = 1 - smoothstep(.002,.006,abs(radius - size - pop * .08));
                float dome = (1 - smoothstep(size-.005,size,radius)) * (1 - smoothstep(.22,.24,age));
                float gleam = 1 - smoothstep(.003,.012,length(p - size * float2(-.35,.38)));
                water = lerp(water, half3(.15,.31,.045) + gleam * half3(.6,.65,.27), dome * growth);
                return water + half3(.22,.31,.085) * rim * growth * (1-pop);
            }
            #endif

            half4 Frag(Varyings input) : SV_Target
            {
                float2 worldXZ = input.world;
                half shore = input.color.a;
                half wave = sin(2.7 * worldXZ.y + 1.4 * sin(worldXZ.x * 1.07 - _Time.y * .79) + .89 * _Time.y);
                half chop = sin(worldXZ.x * 2.9 + worldXZ.y * .56 - _Time.y * .65);
                half streak = smoothstep(.62, .99, wave) * saturate(chop + .42);
                #if defined(_MARSH)
                float swell = sin(worldXZ.y * 6.4 + wave + _Time.y * 1.14);
                half3 color = lerp(half3(.066,.162,.048), half3(.16,.29,.07), .42 + .16 * swell + .18 * chop + .24 * streak);
                color += half3(.052,.073,.018) * smoothstep(.9,1.,swell) * saturate(wave);
                color = GasPocket(color, worldXZ, _Time.y);
                #else
                half3 color = lerp(half3(.055,.20,.18), half3(.083,.31,.23), streak + .14 * chop);
                #endif
                color += half3(.45,.22,.025) * input.color.r * (.39 + .32 * wave);
                color += half3(.13,.25,.08) * (smoothstep(.06,.22,shore) - smoothstep(.22,.62,shore));
                return half4(color, shore * (.77 + streak * .07));
            }
            ENDHLSL
        }
    }
}
