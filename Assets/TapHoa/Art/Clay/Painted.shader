// Sun on the floor, shadows of wires and lamp light on the street that are painted, not worked out (ADR-0007, section 4). Lies on the floor under
// the rings. The colour of the sun and how clear it is come from ShopLighting. Takes no light and no shadow.
Shader "TapHoa/Painted"
{
    Properties
    {
        _Sun("How much light a pane of sun adds", Range(0, 1)) = 0.3
        _Lamp("How much light a lamp adds", Range(0, 1)) = 0.3
        _Dark("How dark a shadow is", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }

        Pass
        {
            Name "Painted"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _Sun;
                half _Lamp;
                half _Dark;
            CBUFFER_END

            half4 _TapHoaPainted; // colour of the sun, and how clear sun and shadow are
            half4 _TapHoaGlow;    // colour of the lamps, and how much of the night is there

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0; // how much, and 0 for sun, 1 for shadow or 2 for lamps
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = half2(i.uv);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half much = i.uv.x * i.uv.x * (3.0h - 2.0h * i.uv.x) ;
                half isLamp = step(1.5h, i.uv.y);
                half isShadow = step(0.5h, i.uv.y) - isLamp;
                half3 light = _TapHoaPainted.rgb * (_Sun * _TapHoaPainted.a * (1.0h - isShadow - isLamp))
                    + _TapHoaGlow.rgb * (_Lamp * _TapHoaGlow.a * isLamp);
                return half4(light * much, _Dark * much * _TapHoaPainted.a * isShadow);
            }
            ENDHLSL
        }
    }
}
