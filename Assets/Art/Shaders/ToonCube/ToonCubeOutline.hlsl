// Outline pass of ToonCube: inverted hull, back faces pushed out along the
// clip-space normal so the width stays constant on screen. Colour: a darker tone of the object's LUT row
// (_OutlineFromColor) or _OutlineColor. The pass's stencil test (in the .shader) keeps it outside the group.
#ifndef TOON_CUBE_OUTLINE_INCLUDED
#define TOON_CUBE_OUTLINE_INCLUDED

TEXTURE2D(_Gradient); SAMPLER(sampler_Gradient);

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float, _ID)
UNITY_INSTANCING_BUFFER_END(Props)

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
#if defined(_OUTLINE_SMOOTHNORMALS)
    float4 color      : COLOR; // object-space averaged normal * 0.5 + 0.5
#endif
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
    // Push the back faces out along the clip-space normal; scaling by w keeps the width
    // constant on screen, the aspect fix keeps it even on both axes.
    #if defined(_OUTLINE_SMOOTHNORMALS)
    float3 normalOS = input.color.rgb * 2.0 - 1.0;
    #else
    float3 normalOS = input.normalOS;
    #endif
    float3 normalWS = TransformObjectToWorldNormal(normalOS);
    float2 normalCS = mul((float3x3)UNITY_MATRIX_VP, normalWS).xy;
    float2 dir      = normalize(normalCS + float2(1e-5, 1e-5));
    // Radial: push away from the object's origin on screen instead (a grown silhouette). For flat,
    // icon-like meshes whose back faces point away from the camera, or loops whose inner edge
    // would fill the hole.
    float4 originCS = TransformObjectToHClip(float3(0, 0, 0));
    float2 radial   = output.positionHCS.xy / output.positionHCS.w - originCS.xy / originCS.w;
    radial.x       *= _ScreenParams.x / _ScreenParams.y;
    dir             = normalize(lerp(dir, normalize(radial + float2(1e-5, 1e-5)), _OutlineRadial) + float2(1e-5, 1e-5));
    float2 offset   = dir * (_OutlineWidth * 0.01 * _UseOutline * (1.0 - _OutlineInside));
    offset.x *= _ScreenParams.y / _ScreenParams.x;
    output.positionHCS.xy += offset * output.positionHCS.w;
    // Depth Bias: the hull is drawn at the back faces' depth, so a sprite just behind the
    // object (drawn later, transparent queue) can paint over it; pull it toward the camera.
    #if UNITY_REVERSED_Z
    output.positionHCS.z += _OutlineDepthBias * output.positionHCS.w;
    #else
    output.positionHCS.z -= _OutlineDepthBias * output.positionHCS.w;
    #endif
    return output;
}

half4 OutlineFrag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    // Same row lookup as the lit pass, at a fixed darker tone.
#ifdef _BASECOLOR
    half3 tone = _BaseColor.rgb * _OutlineDarken;   // no LUT row: darken the hand-picked colour
#else
    float slot = UNITY_ACCESS_INSTANCED_PROP(Props, _ID);
    float v    = saturate((max(1.0, slot) - 0.5) / max(1.0, _Gradient_TexelSize.w));
    half3 tone = SAMPLE_TEXTURE2D(_Gradient, sampler_Gradient, float2(_OutlineTone, v)).rgb * _OutlineDarken;
#endif
    return half4(lerp(_OutlineColor.rgb, tone, _OutlineFromColor), 1.0h);
}

#endif
