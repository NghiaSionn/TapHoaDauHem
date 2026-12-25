// The wall to the street and the roof of the shop. They stand there while the shopkeeper is outside, and fade when he or she
// goes in, so nothing hides the shop. HouseView sets _TapHoaHouse. Takes light like TapHoa/Clay, casts no shadow.
// The whole part of u says what stays of a piece: 0 nothing, 1 a hint, 2 a clear hint. See models.py, house_of_the_shop.
Shader "TapHoa/House"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette. Alpha below 1 glows at night, see clay_kit.py", 2D) = "white" {}
        [NoScaleOffset] _DetailMap("Paint: wood, plaster, brush, roof tiles", 2D) = "gray" {}
        _Wall("What stays of the wall when open", Range(0, 1)) = 0.06
        _Frame("What stays of the door and the windows when open", Range(0, 1)) = 0.28
    }

    SubShader
    {
        // After everything else that is see-through, so what lies behind the glassy wall is already there.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseMap_TexelSize;
            half _Wall;
            half _Frame;
        CBUFFER_END

        half _TapHoaHouse; // 1 closed, 0 open

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float3 place : TEXCOORD1;
            half4 kinds : COLOR;
        };

        half AlphaOf(float u)
        {
            half least = u < 1.0 ? 0.0h : u < 2.0 ? _Wall : _Frame;
            return lerp(least, 1.0h, _TapHoaHouse);
        }

        // A piece that is gone becomes a point off the screen, so it costs no pixels.
        float4 PlaceOf(float3 positionWS, half alpha)
        {
            return alpha < 0.004h ? float4(2.0, 2.0, 2.0, 1.0) : TransformWorldToHClip(positionWS);
        }
        ENDHLSL

        // First only the depth: then every pixel shows the nearest piece and no other through it.
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(Attributes i) : SV_POSITION
            {
                return PlaceOf(TransformObjectToWorld(i.positionOS.xyz), AlphaOf(i.uv.x));
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "ClayPaint.hlsl"
            #include "ClayLight.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 ambient : TEXCOORD3; // and alpha
                float3 place : TEXCOORD4;
                half4 kinds : TEXCOORD5;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                half alpha = AlphaOf(i.uv.x);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = PlaceOf(o.positionWS, alpha);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = float2(frac(i.uv.x), i.uv.y);
                o.ambient = half4(SampleSH(o.normalWS), alpha);
                o.place = i.place;
                o.kinds = i.kinds;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 paint = ClayColour(i.uv, _BaseMap_TexelSize, 0.5h);
                paint.rgb = ClayPaint(paint.rgb, i.place, i.kinds, 1.0h);
                return half4(ClayLight(paint, 1.0h, i.ambient.rgb, i.positionWS, normalize(i.normalWS)), i.ambient.a);
            }
            ENDHLSL
        }
    }
}
