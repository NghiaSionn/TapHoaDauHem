// What a model looks like before light falls on it: the colour or small picture from the world's picture, the paint that lies on
// it, and the soft shade in its corners. Written by Art/Source~/paint.py and stickers.py.
#ifndef TAPHOA_CLAY_PAINT
#define TAPHOA_CLAY_PAINT

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D(_DetailMap);
SAMPLER(sampler_DetailMap);

// colours is the part of the picture, from its upper left corner, that holds squares of one colour. Those are read sharp, for
// a smaller copy of the picture would mix the neighbours. 0 is a usual picture.
half4 ClayColour(float2 uv, float4 size, half colours)
{
    float2 dx = ddx(uv) * size.zw, dy = ddy(uv) * size.zw;
    float level = 0.5 * log2(max(max(dot(dx, dx), dot(dy, dy)), 1e-8));
    half isColour = step(uv.x, colours) * step(1.0h - colours, uv.y);
    return SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, max(level, 0.0) * (1.0h - isColour));
}

// place: where on the detail picture (xy) and how much light reaches this corner (z). kinds: wood, plaster, brush, roof tiles.
// amount is 0 for models without this data.
half3 ClayPaint(half3 colour, float3 place, half4 kinds, half amount)
{
    half4 paint = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, place.xy);
    half tone = dot(paint - 0.5h, kinds) * 2.0h * amount;
    colour *= 1.0h + tone;
    colour += half3(0.05h, 0.015h, -0.015h) * max(-tone, 0.0h); // Dark places are warm, never grey.
    return colour * lerp(half3(0.42h, 0.32h, 0.33h), 1.0h, lerp(1.0h, half(place.z), amount));
}

#endif
