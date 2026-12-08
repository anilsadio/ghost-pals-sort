// Outline pass of ToonGhost: inverted hull, pushed out along the clip-space normal so the width stays
// constant on screen; flat _OutlineColor. The pass's stencil test (in the .shader) keeps it outside the body.
#ifndef TOON_GHOST_OUTLINE_INCLUDED
#define TOON_GHOST_OUTLINE_INCLUDED

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct Varyings
{
    float4 positionHCS : SV_POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

Varyings OutlineVert(Attributes input)
{
    Varyings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
    // Scaling by w keeps the width constant on screen; the aspect fix keeps it even on both axes.
    float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
    float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
    // The outline thins out with the reveal wipe, so it is gone when the Pal swaps to its color material.
    float2 offset   = normalize(normalCS + float2(1e-5, 1e-5)) * (_OutlineWidth * 0.01 * _QuestionIntensity);
    offset.x *= _ScreenParams.y / _ScreenParams.x;
    output.positionHCS.xy += offset * output.positionHCS.w;
    return output;
}

half4 OutlineFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    return half4(_OutlineColor.rgb, 1.0h);
}

#endif
