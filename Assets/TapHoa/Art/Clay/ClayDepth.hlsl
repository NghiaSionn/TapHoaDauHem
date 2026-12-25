// The depth of a clay part. Clay.shader and ClayMany.shader both use it.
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
