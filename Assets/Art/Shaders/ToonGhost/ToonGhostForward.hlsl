// ForwardLit vertex/fragment of ToonGhost (see ToonGhost.shader for the look).
#ifndef TOON_GHOST_FORWARD_INCLUDED
#define TOON_GHOST_FORWARD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_QuestionTex); SAMPLER(sampler_QuestionTex);

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionHCS : SV_POSITION;
    float3 positionWS  : TEXCOORD0;
    float3 normalWS    : TEXCOORD1;
    half3  shadowCol   : TEXCOORD2;   // per-material constants, derived once per vertex
    half3  lightCol    : TEXCOORD3;
    half   fogFactor   : TEXCOORD4;
    float3 positionOS  : TEXCOORD5;   // object space; y = height above the pivot
    float2 uvQuestion  : TEXCOORD6;   // "?" pattern: position projected on the camera plane
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// --- HSV helpers (gamma space, h in 0..1) -----------------------------
half3 ToonRgbToHsv(half3 c)
{
    half4 K = half4(0.0h, -1.0h / 3.0h, 2.0h / 3.0h, -1.0h);
    half4 p = lerp(half4(c.bg, K.wz), half4(c.gb, K.xy), step(c.b, c.g));
    half4 q = lerp(half4(p.xyw, c.r), half4(c.r, p.yzx), step(p.x, c.r));
    half  d = q.x - min(q.w, q.y);
    half  e = 1.0e-4h;
    return half3(abs(q.z + (q.w - q.y) / (6.0h * d + e)), d / (q.x + e), q.x);
}
half3 ToonHsvToRgb(half3 c)
{
    half3 p = abs(frac(c.xxx + half3(1.0h, 2.0h / 3.0h, 1.0h / 3.0h)) * 6.0h - 3.0h);
    return c.z * lerp(half3(1, 1, 1), saturate(p - 1.0h), c.y);
}
// Signed shortest hue distance a -> b, wrapped to -0.5..0.5.
half HueDelta(half a, half b)
{
    half d = b - a;
    return d - round(d);
}
// Moves hue h up to 'amount' toward whichever of targetA / targetB is closer.
half ShiftHueToward(half h, half targetA, half targetB, half amount)
{
    half dA = HueDelta(h, targetA);
    half dB = HueDelta(h, targetB);
    half d  = abs(dA) <= abs(dB) ? dA : dB;
    return frac(h + clamp(d, -amount, amount));
}

void DeriveColors(half3 baseCol, out half3 shadowCol, out half3 lightCol)
{
    half3 hsv = ToonRgbToHsv(LinearToSRGB(baseCol));

    half3 sh = hsv;
    sh.x = ShiftHueToward(hsv.x, 0.0h, 2.0h / 3.0h, _ShadowHueShift);          // red / blue
    sh.y = saturate(hsv.y + _ShadowSaturate);
    sh.z = hsv.z * (1.0h - _ShadowDarken);

    half3 li = hsv;
    li.x = ShiftHueToward(hsv.x, 1.0h / 6.0h, 0.5h, _LightHueShift);            // yellow / cyan
    li.y = hsv.y * (1.0h - _LightDesaturate);
    li.z = saturate(hsv.z + _LightBrighten);

    shadowCol = SRGBToLinear(ToonHsvToRgb(sh));
    lightCol  = SRGBToLinear(ToonHsvToRgb(li));
}

// _LightYaw / _LightPitch (deg) are authored in a camera frame (x right, y up, z away from camera) tilted
// by _CLViewPitch. Yaw 0 = light comes from the top of the screen, +90 = from the right, -90 = from the
// left, 180 = from the camera. Pitch = how steeply it falls. Converted back to world space here.
half3 CustomLightDirWS()
{
    float  yaw   = radians(_LightYaw);
    float  pitch = radians(_LightPitch);
    float  cosP  = cos(pitch);
    float3 Lf    = float3(-sin(yaw) * cosP, -sin(pitch), -cos(yaw) * cosP);
    float sp, cp;
    sincos(radians(_CLViewPitch), sp, cp);
    float3 U = float3(0,  cp, sp);
    float3 F = float3(0, -sp, cp);
    float3 travel = Lf.x * float3(1, 0, 0) + Lf.y * U + Lf.z * F;  // direction light travels
    return (half3)normalize(-travel);                              // surface -> light
}

half Band(half x, half threshold, half smoothness)
{
    return smoothstep(threshold - smoothness * 0.5h, threshold + smoothness * 0.5h, x);
}

Varyings vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
    output.positionHCS = pos.positionCS;
    output.positionWS  = pos.positionWS;
    output.normalWS    = TransformObjectToWorldNormal(input.normalOS);
    output.positionOS  = input.positionOS.xyz;
    output.fogFactor   = ComputeFogFactor(pos.positionCS.z);
    DeriveColors(_BaseColor.rgb, output.shadowCol, output.lightCol);

    // Pivot-relative position on the camera's right/up axes: the pattern runs across the body unbroken
    // and moves with it; its size follows the object's scale.
    float3 pivotWS  = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float3 relWS    = pos.positionWS - pivotWS;
    float  objScale = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    output.uvQuestion = float2(dot(relWS, UNITY_MATRIX_V[0].xyz), dot(relWS, UNITY_MATRIX_V[1].xyz))
                      / max(1e-4, _QuestionSize * objScale);
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
    half3 N = (half3)normalize(input.normalWS);

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
    half3 L = CustomLightDirWS();
    half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ReceiveShadowStrength);

    half3 baseCol   = _BaseColor.rgb;
    half3 shadowCol = input.shadowCol;
    half3 lightCol  = input.lightCol;

    // Question marks: the scrolling pattern replaces the base color by its alpha; its shadow and light
    // versions keep the base color's brightness ratios, so it is shaded the same way.
    float2 quv  = input.uvQuestion + _Time.y * _QuestionScroll.xy;
    half4  qTex = SAMPLE_TEXTURE2D(_QuestionTex, sampler_QuestionTex, quv);

    // Wipe: as _QuestionIntensity goes 1 -> 0 the hidden look leaves along the camera's up axis (from the bottom
    // at _QuestionWipeAngle 0, from the top at 180, so it reads the same however the Pal turns), along a wavy
    // line with a bright edge, over the wipe box.
    float3 camUp    = normalize(UNITY_MATRIX_V[1].xyz);
    float3 camSide  = normalize(UNITY_MATRIX_V[0].xyz);
    float  wa       = radians(_QuestionWipeAngle);   // + tilts the line so the reveal runs toward the left
    float3 upWS     = normalize(cos(wa) * camUp - sin(wa) * camSide);
    float3 sideWS   = normalize(cos(wa) * camSide + sin(wa) * camUp);
    float3 centerWS = TransformObjectToWorld(_BoxCenter.xyz);
    float3 ax = UNITY_MATRIX_M._m00_m10_m20, ay = UNITY_MATRIX_M._m01_m11_m21, az = UNITY_MATRIX_M._m02_m12_m22;
    float  halfUp   = abs(dot(upWS, ax)) * _BoxExtents.x + abs(dot(upWS, ay)) * _BoxExtents.y + abs(dot(upWS, az)) * _BoxExtents.z;
    float  halfSide = abs(dot(sideWS, ax)) * _BoxExtents.x + abs(dot(sideWS, ay)) * _BoxExtents.y + abs(dot(sideWS, az)) * _BoxExtents.z;
    float3 wp       = input.positionWS - centerWS;
    float  hn       = (dot(wp, upWS) + halfUp) / max(2.0 * halfUp, 1e-4);
    float  across   = dot(wp, sideWS) / max(halfSide, 1e-4);
    float  wave     = sin(across * 3.14159265 * _QuestionWipeWaveCount * 0.5 + _Time.y * _QuestionWipeWaveSpeed) * _QuestionWipeWave;
    float  reach    = _QuestionWipeEdgeWidth + _QuestionWipeWave + _QuestionWipeSoftness;
    float  level    = lerp(-reach, 1.0 + reach, 1.0 - _QuestionIntensity);
    float  d        = hn + wave - level;
    half   hiddenMask = (half)smoothstep(-_QuestionWipeSoftness, _QuestionWipeSoftness, d);
    half   qMask    = qTex.a;
    half   wipeEdge = (half)(1.0 - smoothstep(0.0, max(_QuestionWipeEdgeWidth, 1e-4), abs(d))) * _QuestionWipeEdgeColor.a;

    half baseLum = max(Luminance(baseCol), 1e-3h);
    shadowCol = lerp(shadowCol, qTex.rgb * (Luminance(shadowCol) / baseLum), qMask);
    lightCol  = lerp(lightCol,  saturate(qTex.rgb * (Luminance(lightCol) / baseLum)), qMask);
    baseCol   = lerp(baseCol, qTex.rgb, qMask);

    // shadow | base | light bands; received shadow can only darken. _LightBandStrength turns the lighter
    // edge off without touching the shadow side.
    half ndl       = dot(N, L) * 0.5h + 0.5h;
    half shadeMask = Band(ndl, _ShadowThreshold, _ShadowSmoothness) * shadowAtten;
    half lightMask = Band(ndl, _LightThreshold, _LightSmoothness) * shadowAtten * _LightBandStrength;
    half3 color    = lerp(shadowCol, baseCol, shadeMask);
    color          = lerp(color, lightCol, lightMask);

    // Bottom gradient: the lower body fades into the shadow color.
    half bottom = pow(1.0h - saturate(input.positionOS.y / _BottomGradientHeight), _BottomGradientFalloff);
    color = lerp(color, shadowCol * (1.0h - _BottomGradientDarken), bottom * _BottomGradientStrength);

    // Uncovered part: lit like the Pal's own Simple Lit color material (URP Blinn-Phong, diffuse only, main
    // light + shadows + ambient SH) in _RevealColor, so the swap to that material when the wipe ends is seamless.
    if (hiddenMask < 0.999h)
    {
        InputData inputData = (InputData)0;
        inputData.positionWS = input.positionWS;
        inputData.normalWS = N;
        inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
        inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
        inputData.fogCoord = input.fogFactor;
        inputData.bakedGI = SampleSH(N);
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionHCS);
        inputData.shadowMask = half4(1, 1, 1, 1);
        SurfaceData surface = (SurfaceData)0;
        surface.albedo = _RevealColor.rgb;
        surface.alpha = 1.0h;
        surface.occlusion = 1.0h;
        half3 revealed = UniversalFragmentBlinnPhong(inputData, surface).rgb;
        color = lerp(revealed, color, hiddenMask);
    }

    color = lerp(color, _QuestionWipeEdgeColor.rgb, wipeEdge);   // the bright line the reveal wipes along
    color = MixFog(color, input.fogFactor);
    return half4(color, 1.0h);
}

#endif
