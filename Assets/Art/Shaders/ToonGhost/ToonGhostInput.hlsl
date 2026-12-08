// Material cbuffer shared by every pass of ToonGhost (one cbuffer per shader -> SRP Batcher).
#ifndef TOON_GHOST_INPUT_INCLUDED
#define TOON_GHOST_INPUT_INCLUDED

CBUFFER_START(UnityPerMaterial)
    half4  _BaseColor, _RevealColor;
    half   _ShadowDarken, _ShadowSaturate, _ShadowHueShift;
    half   _LightBrighten, _LightDesaturate, _LightHueShift;
    half   _ShadowThreshold, _ShadowSmoothness, _LightThreshold, _LightSmoothness;
    half   _ReceiveShadowStrength, _LightBandStrength;
    half   _BottomGradientStrength, _BottomGradientHeight, _BottomGradientFalloff, _BottomGradientDarken;
    half   _LightYaw, _LightPitch, _CLViewPitch;
    half4  _OutlineColor;
    float  _OutlineWidth;
    float4 _QuestionScroll;
    float  _QuestionSize, _QuestionIntensity;
    half4  _QuestionWipeEdgeColor;
    half   _QuestionWipeEdgeWidth, _QuestionWipeSoftness, _QuestionWipeWave, _QuestionWipeWaveCount, _QuestionWipeWaveSpeed;
    half   _QuestionWipeAngle;
    float4 _BoxCenter, _BoxExtents;
CBUFFER_END

#endif
