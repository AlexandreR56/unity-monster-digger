Shader "Monster Digger/Cemetery Flame"
{
    Properties { _Amber ("Amber", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "Flame"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            half _Amber;
            struct Attributes
            {
                float3 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float3 scale = float3(length(GetObjectToWorldMatrix()._m00_m10_m20),
                    length(GetObjectToWorldMatrix()._m01_m11_m21), 1);
                float3 viewPosition = TransformWorldToView(origin);
                viewPosition.xy += input.position.xy * scale.xy;
                viewPosition.z += 0.025 * scale.y;

                Varyings output;
                output.position = mul(GetViewToHClipMatrix(), float4(viewPosition, 1));
                output.uv = input.uv;
                output.phase = dot(origin.xz, float2(0.63, 0.41));
                return output;
            }

            float Hash(float2 cell)
            {
                cell = frac(cell * float2(0.3183, 0.3679)) + 0.11;
                return frac(cell.x * cell.y * (cell.x + cell.y) * 74.67);
            }

            float Noise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 w = frac(uv);
                w = w * w * (3 - 2 * w);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), w.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), w.x), w.y);
            }

            float Tongue(float2 p, float reach, float radius, float root, float bend)
            {
                float y = saturate(p.y / reach);
                float axis = root * y + bend * y * y;
                float belly = lerp(0.91, 1.15, smoothstep(0.05, 0.29, y));
                float taper = belly * (1 - smoothstep(0.16, 1, y));
                float edge = radius * taper - abs(p.x - axis);
                return min(edge, (reach - p.y) * 1.35);
            }

            float Ember(float2 p, float phase, float side)
            {
                float life = frac(phase);
                float2 origin = float2(side * (0.13 + life * 0.38) + sin(life * 7 + phase) * 0.08,
                    0.45 + life * 0.55);
                float2 delta = (p - origin) * float2(0.8, 1.85);
                float fade = smoothstep(0.04, 0.17, life) * (1 - smoothstep(0.62, 0.98, life));
                return (1 - smoothstep(0.017, 0.060, length(delta))) * fade;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float t = _Time.y + input.phase;
                float2 p = float2((input.uv.x - 0.5) * 2, input.uv.y);
                float flow = Noise(float2(p.x * 3.2, p.y * 6.7 - t * 5.3) + 10);
                float flicker = Noise(float2(9.4, t * 6.2));
                float lean = sin(t * 7.3) * 0.18 + (flicker - 0.5) * 0.39;
                float2 warped = float2(p.x + (flow - 0.5) * (0.10 + p.y * 0.35), p.y);
                float centerHeight = 0.68 + flicker * 0.20;
                float center = Tongue(warped, centerHeight, 0.40, 0.04, lean);
                float left = Tongue(warped, 0.37 + 0.29 * flow, 0.27, -0.37,
                    -0.17 + lean * 1.2);
                float right = Tongue(warped, 0.39 + 0.26 * (1 - flow), 0.29, 0.31,
                    0.14 + lean * 1.15);
                float edge = max(center, max(left, right));
                float softness = max(fwidth(edge) * 0.75, 0.019);
                float body = smoothstep(-softness, softness, edge) * smoothstep(0.01, 0.095, p.y);
                body *= 1 - smoothstep(0.76, 0.9, p.y);

                float heat = smoothstep(0.025, 0.29, edge + (flow - 0.45) * 0.13)
                    * (1 - smoothstep(0.13, 0.76, p.y));
                half3 violet = lerp(half3(0.41, 0.039, 0.87), half3(0.22, 0.016, 0.61), p.y);
                half3 flame = lerp(violet, half3(0.88, 0.24, 0.88), saturate(heat * 1.75));
                flame = lerp(flame, half3(1.0, 0.82, 0.86), smoothstep(0.41, 0.95, heat));
                float sparks = max(Ember(p, t * 1.52, -1), Ember(p, t * 1.79 + 0.37, 1) * 0.82);
                half3 ember = half3(0.85, 0.46, 1);
                flame = lerp(flame, half3(1,.20,.025) + heat * half3(.15,.83,.31), _Amber);
                ember = lerp(ember, half3(1,.62,.12), _Amber);
                return half4(flame * body + ember * sparks * (1 - body), saturate(body + sparks * (1 - body)));
            }
            ENDHLSL
        }
    }
}
