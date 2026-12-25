// Everything in the shop that takes light. One sun with a shadow, the light without a direction, one lamp, and squares of
// the palette that glow at night. The lamp and the glow come from ShopLighting and are off when nobody sets them.
// Never reads unity_LightData (ADR-0007, section 3).
Shader "TapHoa/Clay"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette. Alpha below 1 glows at night, see clay_kit.py", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
        CBUFFER_END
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

            float4 _TapHoaLampPosition; // xyz, and 1 / range squared
            float _TapHoaLampLength;    // the lamps hang in a row to the left, metres
            half4 _TapHoaLampColor;
            half4 _TapHoaGlow;          // colour, and how much of the night is there

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half3 ambient : TEXCOORD3;
            };

            Varyings Vert(Attributes i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.ambient = SampleSH(o.normalWS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 normal = normalize(i.normalWS);
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);

                half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(i.positionWS));
                shadow = lerp(shadow, 1.0h, GetMainLightShadowFade(i.positionWS));
                half3 light = i.ambient
                    + _MainLightColor.rgb * (saturate(dot(normal, half3(_MainLightPosition.xyz))) * shadow);

                // Half of the lamp also reaches sides that look away, as light that comes back from the walls.
                float3 toLamp = _TapHoaLampPosition.xyz - i.positionWS;
                toLamp.x -= clamp(toLamp.x, 0.0, _TapHoaLampLength);
                float distance2 = dot(toLamp, toLamp);
                half near = saturate(1.0 - distance2 * _TapHoaLampPosition.w);
                half facing = dot(normal, half3(toLamp * rsqrt(max(distance2, 1e-4)))) * 0.5h + 0.5h;
                light += _TapHoaLampColor.rgb * (near * near * facing);

                half3 colour = paint.rgb * _BaseColor.rgb * light;

                // A lamp shines in its own colour, a window in that of the lamp behind it.
                half isWindow = step(0.5h, paint.a);
                half start = paint.a - 0.5h * isWindow;
                half glow = smoothstep(start, start + 0.35h, _TapHoaGlow.a) * step(paint.a, 0.95h);
                half3 shine = lerp(paint.rgb * 1.6h, _TapHoaGlow.rgb * 1.15h, isWindow);
                return half4(lerp(colour, shine, glow), 1.0h);
            }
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

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 position = TransformObjectToWorld(i.positionOS.xyz);
                float3 normal = TransformObjectToWorldNormal(i.normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(position, normal, _LightDirection)));
            }

            half4 Frag() : SV_Target { return 0; }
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                return TransformObjectToHClip(i.positionOS.xyz);
            }

            half4 Frag(float4 position : SV_POSITION) : SV_Target { return position.z; }
            ENDHLSL
        }
    }
}
