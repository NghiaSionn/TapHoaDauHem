// The colour and light of a clay part. Clay.shader and ClayMany.shader both use it.
#include "ClayPaint.hlsl"
#include "ClayLight.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 uv : TEXCOORD0;
    float3 place : TEXCOORD1;
    half4 kinds : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    half3 normalWS : TEXCOORD1;
    float2 uv : TEXCOORD2;
    half3 ambient : TEXCOORD3;
    float3 place : TEXCOORD4;
    half4 kinds : TEXCOORD5;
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
    o.place = i.place;
    o.kinds = i.kinds;
    return o;
}

half4 Frag(Varyings i) : SV_Target
{
    half4 paint = ClayColour(i.uv, _BaseMap_TexelSize, _Colours);
    paint.rgb = ClayPaint(paint.rgb, i.place, i.kinds, _Paint);
    return half4(ClayLight(paint, _BaseColor.rgb, i.ambient, i.positionWS, normalize(i.normalWS)), 1.0h);
}
