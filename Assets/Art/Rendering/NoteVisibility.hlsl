#ifndef REMIND_NOTE_VISIBILITY_INCLUDED
#define REMIND_NOTE_VISIBILITY_INCLUDED

// Set for every note at once by NoteLineFade (C#). All zero when unset,
// which leaves notes fully visible.
// Origin.xyz: a point on the judgement line, world space.
// Axis.xyz: unit direction notes come from; Axis.w: 1 = on.
// Range.x: distance from the line within which a note is hidden.
// Range.y: further distance over which it fades in.
float4 _REmindNoteFadeOrigin;
float4 _REmindNoteFadeAxis;
float4 _REmindNoteFadeRange;

half NoteVisibility(float3 positionWS)
{
    float distanceToLine = dot(positionWS - _REmindNoteFadeOrigin.xyz,
        _REmindNoteFadeAxis.xyz);
    float shown = saturate((distanceToLine - _REmindNoteFadeRange.x) /
        max(_REmindNoteFadeRange.y, 0.0001));
    return lerp(1.0, shown, _REmindNoteFadeAxis.w);
}

#endif
