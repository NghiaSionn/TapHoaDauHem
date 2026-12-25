// The numbers of a clay material. Inside the buffer the SRP Batcher draws the parts, each with a cheap draw of its own.
// With CLAY_MANY they are outside of it, so the SRP Batcher leaves them alone and equal parts share one instanced draw.
#ifndef CLAY_NUMBERS_INCLUDED
#define CLAY_NUMBERS_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#ifndef CLAY_MANY
CBUFFER_START(UnityPerMaterial)
#endif
float4 _BaseMap_ST;
float4 _BaseMap_TexelSize;
half4 _BaseColor;
half _Colours;
half _Paint;
#ifndef CLAY_MANY
CBUFFER_END
#endif

#endif
