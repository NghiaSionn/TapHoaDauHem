// Clay for things that are there many times: goods, decor, boxes. The same look as Clay.shader, but equal parts are drawn
// together. A material with this shader must have GPU instancing on. ADR-0007, section 2.
Shader "TapHoa/Clay Many"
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
        #define CLAY_MANY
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
            #pragma instancing_options nolightprobe nolightmap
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
            #pragma instancing_options nolightprobe nolightmap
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
            #pragma instancing_options nolightprobe nolightmap
            #include "ClayDepth.hlsl"
            ENDHLSL
        }
    }
}
