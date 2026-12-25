// The shadow of a clay part. Clay.shader and ClayMany.shader both use it.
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
