// Draws nothing, in any pass: for a part of a model that something else has taken the place of (the Apprentice's
// code-built hip lantern, 2026-12-04: the generated lantern hangs from its bone instead). It still casts no shadow,
// writes no depth, has no outline.
Shader "MyGame/Nothing"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "Nothing"
            Tags { "LightMode" = "UniversalForward" }
            ColorMask 0
            ZWrite Off
            ZTest Never

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return float4(0, 0, -2, 1); // (outside the view: never rasterised)
            }

            half4 frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
