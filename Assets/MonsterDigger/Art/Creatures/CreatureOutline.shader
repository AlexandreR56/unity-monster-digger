Shader "Monster Digger/Creature Outline"
{
    Properties
    {
        _OutlineColor ("Color", Color) = (0,0,0,1)
        _OutlineWidth ("Width", Range(0,10)) = 1.8
    }
    SubShader
    {
        Tags { "Queue"="Transparent+112" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Creature silhouette"
            Cull Off
            ZWrite Off
            ZTest LEqual
            ColorMask RGB
            // Only the actor mask can suppress this line, even above an outlined bridge.
            Stencil { Ref 2 ReadMask 2 Comp NotEqual }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
            CBUFFER_END

            float4 Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                // Skinned normals follow the pose. UV4 is optional and is not skinned.
                float3 view = TransformWorldToView(TransformObjectToWorld(positionOS));
                float3 normal = TransformWorldToViewDir(TransformObjectToWorldNormal(normalOS));
                return TransformWViewToHClip(view - normal * (view.z * _OutlineWidth * .001));
            }

            half4 Frag() : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
