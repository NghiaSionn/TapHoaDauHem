// Everything in the shop that takes light. One sun with a shadow, the light without a direction, one lamp, and squares of
// the palette that glow at night. The lamp and the glow come from ShopLighting and are off when nobody sets them.
// Never reads unity_LightData (ADR-0007, section 3).
Shader "TapHoa/Clay"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette. Alpha below 1 glows at night, see clay_kit.py", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _DetailMap("Paint: wood, plaster, brush, roof tiles", 2D) = "gray" {}
        _Colours("Part of the picture that holds plain colours", Range(0, 1)) = 0
        _Paint("How much of the paint and the shade in corners", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "ClayNumbers.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing
            #include "ClayForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ClayShadow.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "ClayDepth.hlsl"
            ENDHLSL
        }
    }
}
