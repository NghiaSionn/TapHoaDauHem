// The light of the shop, for every shader that shows clay. The lamp and the glow come from ShopLighting.
#ifndef TAPHOA_CLAY_LIGHT
#define TAPHOA_CLAY_LIGHT

float4 _TapHoaLampPosition; // xyz, and 1 / range squared
float _TapHoaLampLength;    // the lamps hang in a row to the left, metres
half4 _TapHoaLampColor;
half4 _TapHoaGlow;          // colour, and how much of the night is there

// paint is the colour of the palette: its alpha says when it glows.
half3 ClayLight(half4 paint, half3 tint, half3 ambient, float3 positionWS, half3 normal)
{
    half shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
    shadow = lerp(shadow, 1.0h, GetMainLightShadowFade(positionWS));
    half3 light = ambient
        + _MainLightColor.rgb * (saturate(dot(normal, half3(_MainLightPosition.xyz))) * shadow);

    // Half of the lamp also reaches sides that look away, as light that comes back from the walls.
    float3 toLamp = _TapHoaLampPosition.xyz - positionWS;
    toLamp.x -= clamp(toLamp.x, 0.0, _TapHoaLampLength);
    float distance2 = dot(toLamp, toLamp);
    half near = saturate(1.0 - distance2 * _TapHoaLampPosition.w);
    half facing = dot(normal, half3(toLamp * rsqrt(max(distance2, 1e-4)))) * 0.5h + 0.5h;
    light += _TapHoaLampColor.rgb * (near * near * facing);

    half3 colour = paint.rgb * tint * light;

    // A lamp shines in its own colour, a window in that of the lamp behind it.
    half isWindow = step(0.5h, paint.a);
    half start = paint.a - 0.5h * isWindow;
    half glow = smoothstep(start, start + 0.35h, _TapHoaGlow.a) * step(paint.a, 0.95h);
    half3 shine = lerp(paint.rgb * 1.6h, _TapHoaGlow.rgb * 1.15h, isWindow);
    return lerp(colour, shine, glow);
}

#endif
