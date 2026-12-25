Shader "Monster Digger/Creature Mask"
{
    SubShader
    {
        Tags { "Queue"="Transparent+111" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Creature mask"
            Cull Off
            ZWrite Off
            ZTest LEqual
            ColorMask 0
            Stencil { Ref 2 WriteMask 2 Pass Replace }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
