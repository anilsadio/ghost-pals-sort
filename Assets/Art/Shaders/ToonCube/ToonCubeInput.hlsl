// Material cbuffer shared by every pass of ToonCube (one cbuffer per shader -> SRP Batcher).
#ifndef TOON_CUBE_INPUT_INCLUDED
#define TOON_CUBE_INPUT_INCLUDED

CBUFFER_START(UnityPerMaterial)
    half   _ShadowDarken, _ShadowSaturate, _ShadowHueShift;
    half   _LightBrighten, _LightDesaturate, _LightHueShift;
    half   _ShadowThreshold, _ShadowSmoothness, _LightThreshold, _LightSmoothness;
    half   _ReceiveShadowStrength, _OcclusionStrength;
    float4 _ColorTex_ST;
    half   _UseColorTex, _ColorTexStrength, _ColorTexKeepPaint;
    half   _ColorTexDarkSaturate, _ColorTexDarkHueShift, _ColorTexAlphaOpacity;
    float4 _ColorTex_TexelSize, _CrackTex1_TexelSize, _CrackCentre;
    float  _CrackSize;
    half   _CrackStage, _CrackFlipY, _CrackWhiten, _CrackOpacity;
    half4  _GlassTint;
    half   _UseGlass, _GlassLighten, _GlassTintStrength, _GlassLineWhiteness, _GlassRimStrength, _GlassStreakStrength;
    half4  _GlassShellRimColor, _GlassShellLineColor, _GlassShellBaseColor, _GlassShellInnerLineColor;
    half   _GlassShellAlpha, _GlassShellRimWidth, _GlassShellRimSoftness, _GlassShellRimOpacity, _GlassShellLineWidth;
    half   _GlassShellInnerLineWidth;
    float  _GlassShellBaseHeight, _GlassShellBaseLineWidth;
    half4  _GlassShellSoftRimColor, _GlassShellStreakColor;
    float4 _GlassShellSpotDir;
    half   _GlassShellSoftRimPower, _GlassShellSoftRimIntensity;
    half   _GlassShellStreakPos, _GlassShellStreakWidth, _GlassShellStreakIntensity;
    half   _GlassShellStreakMirror;
    half   _GlassShellSpotPower, _GlassShellSpotIntensity;
    half   _GlassShellArcPos, _GlassShellArcWidth, _GlassShellArcLength, _GlassShellArcIntensity;
    half   _GlassShellArcBend;
    half   _BumpScale;
    half   _BottomGradientStrength, _BottomGradientHeight, _BottomGradientFalloff, _BottomGradientDarken;
    float4 _LengthGradientAxis;
    float  _LengthGradientStart, _LengthGradientEnd;
    half   _LengthGradientStrength, _LengthGradientFalloff, _LengthGradientUpOnly, _LengthGradientDarken;
    half   _LengthGradientSaturate, _LengthGradientHueShift;
    half   _LightBandStrength;
    half   _HighlightStrength, _HighlightWhiteness, _HighlightYaw, _HighlightPitch;
    half   _HighlightThickness, _HighlightLength, _HighlightSoftness;
    half   _SideShadeStrength, _SideShadeFalloff;
    half   _AmbientStrength;
    half   _LightYaw, _LightPitch;
    half   _CLViewPitch;
    float4 _Gradient_TexelSize;   // (1/w, 1/h, w, h); h = atlas row count
    half   _LutU;
    half4  _BaseColor;
    half4  _OutlineColor;
    half   _OutlineFromColor, _OutlineTone, _OutlineDarken;
    float  _OutlineWidth, _UseOutline, _OutlineInside, _OutlineInsideHalfSize, _OutlineDepthBias, _OutlineRadial;
    float4 _BoxCenter, _BoxExtents;
    float4 _QuestionTiling, _QuestionScroll;
    float  _QuestionContinuousSize;
    half4  _QuestionWipeEdgeColor;
    half   _QuestionWipeEdgeWidth, _QuestionWipeSoftness, _QuestionWipeWave, _QuestionWipeWaveCount, _QuestionWipeWaveSpeed;
    half   _QuestionWipeAngle;
CBUFFER_END

#endif
