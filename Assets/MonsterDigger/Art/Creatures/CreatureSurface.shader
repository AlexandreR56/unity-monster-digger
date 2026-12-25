Shader "Monster Digger/Creature Surface"
{
    Properties
    {
        [MainTexture] _BaseMap ("Paint", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = .12
        _Metallic ("Metallic", Range(0,1)) = 0
        _EmissionMap ("Flash mask", 2D) = "white" {}
        [HDR] _EmissionColor ("Flash", Color) = (0,0,0,1)
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _Surface ("Surface", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #define _EMISSION 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

            // Grade only the painted midtones. Keep ivory, highlights and hit flashes intact.
            void CreatureSurface(float2 uv, out SurfaceData surface)
            {
                InitializeStandardLitSurfaceData(uv, surface);
                half3 paint = surface.albedo;
                half peak = max(paint.r, max(paint.g, paint.b));
                half shadow = saturate(1.0h - peak);
                // Expand chroma around the strongest channel, tapering off on pale bones.
                const half vibrance = .74h;
                const half lift = 2.55h;
                half strength = vibrance * saturate(1.14h - 1.42h * peak);
                half3 pigment = max(.16h * paint, paint + (paint - peak) * strength);
                half3 bright = pigment * (1.0h + lift * shadow * shadow * shadow);
                surface.albedo = saturate(bright);
                surface.emission += bright * (.19h * shadow);
            }

            #define InitializeStandardLitSurfaceData CreatureSurface
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
