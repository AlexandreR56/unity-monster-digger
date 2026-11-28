// QuickOutline-compatible fill pass; extrusion is measured in screen pixels.
Shader "Monster Kitchen/Coins/Pixel Outline Fill"
{
    Properties
    {
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        _OutlineColor ("Outline Color", Color) = (0, 0, 0, 1)
        _OutlineWidth ("Outline Pixels", Range(0, 10)) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+110" "RenderType" = "Transparent" "DisableBatching" = "True" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZTest [_ZTest]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB
            Stencil { Ref 1 Comp NotEqual }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float3 smoothNormal : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 position : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            fixed4 _OutlineColor;
            float _OutlineWidth;

            v2f vert(appdata input)
            {
                v2f output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 normal = any(input.smoothNormal) ? input.smoothNormal : input.normal;
                float3 viewNormal = mul((float3x3)UNITY_MATRIX_IT_MV, normal);
                output.position = UnityViewToClipPos(UnityObjectToViewPos(input.vertex));
                float2 projected = mul(UNITY_MATRIX_P, float4(viewNormal, 0)).xy;
                float2 pixelDirection = projected * _ScreenParams.xy;
                pixelDirection *= rsqrt(max(dot(pixelDirection, pixelDirection), 1e-8));
                output.position.xy += pixelDirection * (2.0 * _OutlineWidth / _ScreenParams.xy) * output.position.w;
                return output;
            }
            fixed4 frag(v2f input) : SV_Target { return _OutlineColor; }
            ENDCG
        }
    }
}
