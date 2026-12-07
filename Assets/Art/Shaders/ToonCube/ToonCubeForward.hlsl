// ForwardLit vertex/fragment of ToonCube (see ToonCube.shader for the look).
#ifndef TOON_CUBE_FORWARD_INCLUDED
#define TOON_CUBE_FORWARD_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
TEXTURE2D(_Gradient);     SAMPLER(sampler_Gradient);
TEXTURE2D(_ColorTex);     SAMPLER(sampler_ColorTex);
TEXTURE2D(_GlassMask);    SAMPLER(sampler_GlassMask);
TEXTURE2D(_BumpMap);      SAMPLER(sampler_BumpMap);
TEXTURE2D(_QuestionTex);  SAMPLER(sampler_QuestionTex);
TEXTURE2D(_CrackTex1);    SAMPLER(sampler_CrackTex1);
TEXTURE2D(_CrackTex2);
TEXTURE2D(_CrackTex3);

// Inside outline: XZ scale that pulls the outer edge in by the outline width on screen, worked out at
// the pivot's depth against the cube half width (object space).
float OutlineInsideScale()
{
    float3 pivotWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float  depth   = TransformWorldToHClip(pivotWS).w;
    float  widthWS = _OutlineWidth * 0.01 * _UseOutline * _OutlineInside * depth / abs(UNITY_MATRIX_P._m11); // abs: flipped when rendering into a texture
    float  scaleWS = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    return saturate(1.0 - widthWS / max(scaleWS * _OutlineInsideHalfSize, 1e-4));
}

// Per-object LUT row: set by LutColorId (MPB).
UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float, _ID)
    UNITY_DEFINE_INSTANCED_PROP(float, _QuestionIntensity)
UNITY_INSTANCING_BUFFER_END(Props)

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
#ifdef _NORMALMAP
    float4 tangentOS  : TANGENT;
#endif
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionHCS : SV_POSITION;
    float2 uv          : TEXCOORD0;
    float3 positionWS  : TEXCOORD1;
    float3 normalWS    : TEXCOORD2;
    half3  shadowCol   : TEXCOORD3;   // per-material constants, derived once per vertex
    half3  lightCol    : TEXCOORD4;
    half   fogFactor   : TEXCOORD5;
    float3 positionOS  : TEXCOORD6;   // object space; y = height above the cube base
    half3  baseCol     : TEXCOORD7;   // the LUT row's base color
#ifdef _NORMALMAP
    float4 tangentWS   : TEXCOORD8;   // w = bitangent sign
#endif
#if defined(_QUESTION_ON) && defined(_QUESTION_CONTINUOUS)
    float2 uvQuestion  : TEXCOORD9;   // "?" pattern: position projected on the camera plane
#endif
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

// Base color: LUT row _ID (normalised to V so ids stay valid if the atlas grows), column _LutU.
half3 BaseColor()
{
#ifdef _BASECOLOR
    return _BaseColor.rgb;
#else
    float rows = max(1.0, _Gradient_TexelSize.w);
    float v    = saturate((max(1.0, UNITY_ACCESS_INSTANCED_PROP(Props, _ID)) - 0.5) / rows);
    return SAMPLE_TEXTURE2D_LOD(_Gradient, sampler_Gradient, float2(_LutU, v), 0).rgb;
#endif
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

// _LightYaw / _LightPitch (deg) are authored in a camera frame (x right, y up,
// z away from camera) tilted by _CLViewPitch. Yaw 0 = light comes from the far side
// (top of the screen), +90 = from the right, -90 = from the left, 180 = from the
// camera. Pitch = how steeply it falls. Converted back to world space here.
half3 DirFromYawPitch(float yawDeg, float pitchDeg)
{
    float  yaw   = radians(yawDeg);
    float  pitch = radians(pitchDeg);
    float  cosP  = cos(pitch);
    float3 Lf    = float3(-sin(yaw) * cosP, -sin(pitch), -cos(yaw) * cosP);
    float sp, cp;
    sincos(radians(_CLViewPitch), sp, cp);
    float3 U = float3(0,  cp, sp);
    float3 F = float3(0, -sp, cp);
    float3 travel = Lf.x * float3(1, 0, 0) + Lf.y * U + Lf.z * F;  // direction light travels
    return (half3)normalize(-travel);                              // surface -> light
}
half3 CustomLightDirWS() { return DirFromYawPitch(_LightYaw, _LightPitch); }

half Band(half x, half threshold, half smoothness)
{
    return smoothstep(threshold - smoothness * 0.5h, threshold + smoothness * 0.5h, x);
}

Varyings vert(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    float3 drawPosOS = input.positionOS.xyz;
    drawPosOS.xz *= OutlineInsideScale();   // the hull stays full size -> the line sits inside the edge
    VertexPositionInputs pos = GetVertexPositionInputs(drawPosOS);
    output.positionHCS = pos.positionCS;
    output.positionWS  = pos.positionWS;
#ifdef _NORMALMAP
    VertexNormalInputs nrm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    output.normalWS    = nrm.normalWS;
    output.tangentWS   = float4(nrm.tangentWS, input.tangentOS.w * GetOddNegativeScale());
#else
    output.normalWS    = TransformObjectToWorldNormal(input.normalOS);
#endif
    output.uv          = input.uv;
    output.positionOS  = input.positionOS.xyz;
    output.fogFactor   = ComputeFogFactor(pos.positionCS.z);
    output.baseCol     = BaseColor();
    DeriveColors(output.baseCol, output.shadowCol, output.lightCol);
#if defined(_QUESTION_ON) && defined(_QUESTION_CONTINUOUS)
    // Pivot-relative position on the camera's right/up axes: top and sides share one plane, so the
    // pattern scrolls across the edges unbroken and moves with the object.
    float3 pivotWS = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float3 relWS   = pos.positionWS - pivotWS;
    // Pattern size follows the object's scale, so a scaled-down car shows the same "?" as one at scale 1.
    float objScale = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
    output.uvQuestion = float2(dot(relWS, UNITY_MATRIX_V[0].xyz), dot(relWS, UNITY_MATRIX_V[1].xyz))
                      / max(1e-4, _QuestionContinuousSize * objScale);
#endif
    return output;
}

half4 frag(Varyings input) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(input);
#ifdef _NORMALMAP
    // Tangent-space normal (uv0) bent into world space; everything below shades with it.
    half3  nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
    float3 bitangentWS = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
    half3 N = (half3)normalize(TransformTangentToWorld(nTS, half3x3(input.tangentWS.xyz, bitangentWS, input.normalWS)));
#else
    half3 N = (half3)normalize(input.normalWS);
#endif

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
    half3 L = CustomLightDirWS();
    half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ReceiveShadowStrength);

    half3 baseCol   = input.baseCol;
    half3 shadowCol = input.shadowCol;
    half3 lightCol  = input.lightCol;

    // Color Texture (uv0): multiplies the LUT color (white = LUT color unchanged); shadow/light are
    // re-derived from it so it shades like the LUT color.
    half texAlpha = 1.0h;   // Glass Shell body opacity follows it when Opacity From Texture Alpha is on
    if (_UseColorTex > 0.5h)
    {
        half4 ct = SAMPLE_TEXTURE2D(_ColorTex, sampler_ColorTex, input.uv * _ColorTex_ST.xy + _ColorTex_ST.zw);
        texAlpha = ct.a;
        half3 tc = baseCol * ct.rgb;
        // Keep Paint: painted texels (alpha) show their own colour instead of tinting the base color;
        // unpainted ones (alpha 0) keep the base color through the alpha lerp below.
        tc = lerp(tc, ct.rgb, _ColorTexKeepPaint);
        // Dark Texels: grey paint goes deeper and warmer instead of muddy; the darker the texel, the more.
        half  dark = saturate(1.0h - Luminance(ct.rgb));
        half3 hsv  = ToonRgbToHsv(LinearToSRGB(tc));
        hsv.x = ShiftHueToward(hsv.x, 0.0h, 2.0h / 3.0h, _ColorTexDarkHueShift * dark);   // red / blue
        hsv.y = saturate(hsv.y + _ColorTexDarkSaturate * dark);
        tc    = SRGBToLinear(ToonHsvToRgb(hsv));
        baseCol = lerp(baseCol, tc, ct.a * _ColorTexStrength);
        DeriveColors(baseCol, shadowCol, lightCol);
    }

    // Glass (uv0 mask): R lifts the windows toward a lighter, slightly tinted car color (still shaded);
    // G (rim line) and B (streaks) are drawn on top after lighting, in a light version of the car color.
    half3 glassM = half3(0, 0, 0);
    if (_UseGlass > 0.5h)
    {
        glassM = SAMPLE_TEXTURE2D(_GlassMask, sampler_GlassMask, input.uv).rgb;
        half3 glassCol = lerp(lerp(baseCol, half3(1, 1, 1), _GlassLighten), _GlassTint.rgb, _GlassTintStrength);
        baseCol = lerp(baseCol, glassCol, glassM.r);
        DeriveColors(baseCol, shadowCol, lightCol);
    }

#if defined(_QUESTION_ON)
    // Surprise Map: the scrolling "?" pattern replaces the base color by its alpha; its shadow and
    // light versions keep the same brightness ratio as the LUT color's, so it is shaded the same way.
#ifdef _QUESTION_CONTINUOUS
    float2 quv = input.uvQuestion + _Time.y * _QuestionScroll.xy;
#else
    float2 quv = input.uv * _QuestionTiling.xy + _Time.y * _QuestionScroll.xy;
#endif
    half4 qTex = SAMPLE_TEXTURE2D(_QuestionTex, sampler_QuestionTex, quv);
#ifdef _QUESTION_WIPE
    // Wipe: the pattern leaves from the screen's bottom up (the camera's up, so it reads the same however the object
    // turns) as _QuestionIntensity goes 1 -> 0, along a wavy line with a bright edge on it.
    float3 camUp   = normalize(UNITY_MATRIX_V[1].xyz);
    float3 camSide = normalize(UNITY_MATRIX_V[0].xyz);
    float  wa      = radians(_QuestionWipeAngle);   // + tilts the line so the reveal runs toward the left
    float3 upWS    = normalize(cos(wa) * camUp - sin(wa) * camSide);
    float3 sideWS  = normalize(cos(wa) * camSide + sin(wa) * camUp);
    float3 centerWS = TransformObjectToWorld(_BoxCenter.xyz);
    float3 ax = UNITY_MATRIX_M._m00_m10_m20, ay = UNITY_MATRIX_M._m01_m11_m21, az = UNITY_MATRIX_M._m02_m12_m22;
    float  halfUp   = abs(dot(upWS, ax)) * _BoxExtents.x + abs(dot(upWS, ay)) * _BoxExtents.y + abs(dot(upWS, az)) * _BoxExtents.z;
    float  halfSide = abs(dot(sideWS, ax)) * _BoxExtents.x + abs(dot(sideWS, ay)) * _BoxExtents.y + abs(dot(sideWS, az)) * _BoxExtents.z;
    float3 wp    = input.positionWS - centerWS;
    float  hn    = (dot(wp, upWS) + halfUp) / max(2.0 * halfUp, 1e-4);
    float  across = dot(wp, sideWS) / max(halfSide, 1e-4);
    float  wave  = sin(across * 3.14159265 * _QuestionWipeWaveCount * 0.5 + _Time.y * _QuestionWipeWaveSpeed) * _QuestionWipeWave;
    float  reach = _QuestionWipeEdgeWidth + _QuestionWipeWave + _QuestionWipeSoftness;
    float  level = lerp(-reach, 1.0 + reach, 1.0 - UNITY_ACCESS_INSTANCED_PROP(Props, _QuestionIntensity));
    float  d     = hn + wave - level;
    half   qMask = saturate(qTex.a * smoothstep(-_QuestionWipeSoftness, _QuestionWipeSoftness, d));
    half   wipeEdge = (half)(1.0 - smoothstep(0.0, max(_QuestionWipeEdgeWidth, 1e-4), abs(d))) * _QuestionWipeEdgeColor.a;
#else
    half  qMask = saturate(qTex.a * UNITY_ACCESS_INSTANCED_PROP(Props, _QuestionIntensity));
#endif
    half  baseLum = max(Luminance(baseCol), 1e-3h);
    shadowCol = lerp(shadowCol, qTex.rgb * (Luminance(shadowCol) / baseLum), qMask);
    lightCol  = lerp(lightCol,  saturate(qTex.rgb * (Luminance(lightCol) / baseLum)), qMask);
    baseCol   = lerp(baseCol, qTex.rgb, qMask);
#endif

    // shadow | base | light bands; received shadow can only darken.
    half ndl       = dot(N, L) * 0.5h + 0.5h;
    half shadeMask = Band(ndl, _ShadowThreshold, _ShadowSmoothness) * shadowAtten;
    // The light band is the lighter edge Custom Light draws; _LightBandStrength
    // turns it off without touching the shading/shadow side.
    half lightMask = Band(ndl, _LightThreshold, _LightSmoothness) * shadowAtten * _LightBandStrength;
    half3 color    = lerp(shadowCol, baseCol, shadeMask);
    color          = lerp(color, lightCol, lightMask);

    // AO pulls toward the shadow color (colored crevices, not gray ones).
    half aoRaw = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).r;
    half ao = lerp(1.0h, aoRaw,
                   _OcclusionStrength);
    color = lerp(shadowCol * ao, color, ao);

    // Bottom gradient: base of the cube fades into the shadow color.
    half bottom = pow(1.0h - saturate(input.positionOS.y / _BottomGradientHeight), _BottomGradientFalloff);
    color = lerp(color, shadowCol * (1.0h - _BottomGradientDarken), bottom * _BottomGradientStrength);

    // Length gradient: one end of the object (along an object-space axis) fades into a deeper tone of
    // its own color, e.g. the back of a car's roof seen from above. The tone is made in HSV like the
    // shadow color (darker, more saturated, hue toward red / blue), so yellow goes orange instead of
    // olive. Up Only limits it to upward-facing surfaces.
    if (_LengthGradientStrength > 0.0h)
    {
        float  along  = dot(input.positionOS, normalize(_LengthGradientAxis.xyz + float3(0, 0, 1e-5)));
        half   t      = (half)saturate((along - _LengthGradientEnd) / (_LengthGradientStart - _LengthGradientEnd + 1e-5));
        half   up     = lerp(1.0h, saturate(N.y), _LengthGradientUpOnly);
        half3  hsv    = ToonRgbToHsv(LinearToSRGB(baseCol));
        hsv.x = ShiftHueToward(hsv.x, 0.0h, 2.0h / 3.0h, _LengthGradientHueShift);   // red / blue
        hsv.y = saturate(hsv.y + _LengthGradientSaturate);
        hsv.z = hsv.z * (1.0h - _LengthGradientDarken);
        half3  deep   = SRGBToLinear(ToonHsvToRgb(hsv));
        color = lerp(color, deep, pow(t, _LengthGradientFalloff) * _LengthGradientStrength * up);
    }

    color += max(half3(0, 0, 0), (half3)SampleSH(N)) * baseCol * _AmbientStrength * ao;

    // Side shade: left-facing surfaces fade toward the shadow color.
    half side = pow(saturate(-N.x), _SideShadeFalloff) * _SideShadeStrength;
    color = lerp(color, shadowCol, side);

    half alpha = 1.0h;
    half highlight = 0.0h;

    // Edge highlight: lights the surfaces whose normal points in a chosen direction
    // (same yaw/pitch frame as Custom Light). Flat faces never match a diagonal
    // direction, so only the rounded edge lights up: a streak whose thickness (pitch
    // tolerance) and length along the edge (yaw tolerance) are set separately.
    {
        float sp, cp;
        sincos(radians(_CLViewPitch), sp, cp);
        float3 Nf     = float3(N.x, dot(N, float3(0, cp, sp)), dot(N, float3(0, -sp, cp)));
        float  pitchN = degrees(asin(clamp(Nf.y, -1.0, 1.0)));
        float  yawN   = degrees(atan2(Nf.x, Nf.z));
        float  dYaw   = yawN - _HighlightYaw;
        dYaw         -= 360.0 * round(dYaw / 360.0);
        dYaw         *= cos(radians(pitchN));                    // true angle near the poles
        float  dist   = length(float2(dYaw / _HighlightLength, (pitchN - _HighlightPitch) / _HighlightThickness));
        half   hl     = (half)(1.0 - smoothstep(1.0 - _HighlightSoftness, 1.0, dist));
        highlight     = hl * shadowAtten * _HighlightStrength;
        color = lerp(color, lerp(baseCol, half3(1, 1, 1), _HighlightWhiteness), highlight);
    }

    if (_UseGlass > 0.5h)
    {
        half3 glassLine = lerp(baseCol, half3(1, 1, 1), _GlassLineWhiteness);
        color = lerp(color, glassLine, saturate(glassM.g * _GlassRimStrength + glassM.b * _GlassStreakStrength));
    }

#if defined(_QUESTION_ON) && defined(_QUESTION_WIPE)
    color = lerp(color, _QuestionWipeEdgeColor.rgb, wipeEdge);   // the bright line the reveal wipes along
#endif

#ifdef _ICECRACK
    // Ice Crack: three cumulative crack drawings (white on alpha) cross-faded by Crack Stage 0..3, placed in the
    // Color Texture's UV (Centre / Size, the drawing keeps its own aspect) like SpriteCrack; lines go over the color
    // only where the Color Texture is drawn (its alpha), never change the opacity.
    {
        float2 tuv   = input.uv * _ColorTex_ST.xy + _ColorTex_ST.zw;
        float  texAspect   = _ColorTex_TexelSize.z / max(_ColorTex_TexelSize.w, 1.0);
        float  crackAspect = _CrackTex1_TexelSize.z / max(_CrackTex1_TexelSize.w, 1.0);
        float2 cSize = _CrackSize * float2(1.0, texAspect / max(crackAspect, 1e-3));
        float2 cuv   = (tuv - _CrackCentre.xy) / max(cSize, 1e-3) + 0.5;
        cuv.y = lerp(cuv.y, 1.0 - cuv.y, _CrackFlipY);
        half   inUV  = (half)(all(cuv > 0.0) && all(cuv < 1.0));
        half4 c1 = SAMPLE_TEXTURE2D(_CrackTex1, sampler_CrackTex1, cuv);
        half4 c2 = SAMPLE_TEXTURE2D(_CrackTex2, sampler_CrackTex1, cuv);
        half4 c3 = SAMPLE_TEXTURE2D(_CrackTex3, sampler_CrackTex1, cuv);
        c1.rgb = lerp(c1.rgb, 1.0h, _CrackWhiten); c2.rgb = lerp(c2.rgb, 1.0h, _CrackWhiten); c3.rgb = lerp(c3.rgb, 1.0h, _CrackWhiten);
        c1.a = saturate(c1.a * _CrackOpacity); c2.a = saturate(c2.a * _CrackOpacity); c3.a = saturate(c3.a * _CrackOpacity);
        half4 crack = lerp(half4(c1.rgb, 0.0h), c1, saturate(_CrackStage));
        crack = lerp(crack, c2, saturate(_CrackStage - 1.0h));
        crack = lerp(crack, c3, saturate(_CrackStage - 2.0h));
        float2 cb = min(cuv, 1.0 - cuv);
        crack.a *= inUV * (half)smoothstep(0.0, 0.08, min(cb.x, cb.y)) * step(0.01h, texAlpha);
        color = lerp(color, crack.rgb, crack.a);
    }
#endif

#ifdef _GLASSSHELL
    // Glass Shell: the shaded color is a thin tinted body. Toward the silhouette (view fresnel) the deep wall
    // color takes over and gets opaque, lightening toward the bottom (Base Glow); a bright line marks where the
    // wall starts, a white line runs on the very edge and another along the bottom. Lines are antialiased by
    // their screen-space rate of change, so they stay smooth on flat walls instead of breaking into pixels.
    {
        half3 V        = (half3)normalize(GetWorldSpaceViewDir(input.positionWS));
        half  edge     = 1.0h - saturate(abs(dot(N, V)));                 // 0 facing the camera, 1 on the silhouette
        half  aa       = max((half)fwidth(edge), 1e-3h);
        half  rimStart = 1.0h - _GlassShellRimWidth;
        half  rim      = smoothstep(rimStart - _GlassShellRimSoftness, rimStart, edge);

        float h        = input.positionOS.y;
        float aaH      = max(fwidth(h), 1e-4);
        half  baseT    = (half)pow(1.0 - saturate(h / max(_GlassShellBaseHeight, 1e-3)), 2.0);
        half3 wall     = lerp(_GlassShellRimColor.rgb, _GlassShellBaseColor.rgb, baseT * _GlassShellBaseColor.a);
        color = lerp(color, wall, rim);

        half  inner    = (1.0h - smoothstep(_GlassShellInnerLineWidth * 0.5h, _GlassShellInnerLineWidth * 0.5h + aa, abs(edge - rimStart)))
                       * step(1e-4h, _GlassShellInnerLineWidth) * _GlassShellInnerLineColor.a;
        half  outer    = smoothstep(1.0h - _GlassShellLineWidth - aa, 1.0h - _GlassShellLineWidth, edge)
                       * step(1e-4h, _GlassShellLineWidth);
        half  bottom   = (half)(1.0 - smoothstep(_GlassShellBaseLineWidth, _GlassShellBaseLineWidth + aaH, h))
                       * step(1e-4, _GlassShellBaseLineWidth);
        half  edgeLine = max(outer, bottom) * _GlassShellLineColor.a;
        color = lerp(color, _GlassShellInnerLineColor.rgb, inner);
        color = lerp(color, _GlassShellLineColor.rgb, edgeLine);
        half  bodyA    = saturate(_GlassShellAlpha * lerp(1.0h, texAlpha, _ColorTexAlphaOpacity));
        alpha = max(max(bodyA, rim * _GlassShellRimOpacity), max(max(inner, edgeLine), highlight));

        // Marble GlassToon extras, added on top: smooth fresnel rim, vertical streak at a fixed view-space normal X
        // (a softbox reflection) and a Blinn spot from a fixed view-space light; they follow the camera.
        half3 nVS    = (half3)normalize(TransformWorldToViewDir(N));
        half  soft   = pow(edge, _GlassShellSoftRimPower) * _GlassShellSoftRimIntensity;
        half  sd     = (nVS.x - _GlassShellStreakPos) / _GlassShellStreakWidth;
        half  sdM    = (nVS.x + _GlassShellStreakPos) / _GlassShellStreakWidth;   // Mirror: the same band on the other side
        half  streak = max(exp(-sd * sd), exp(-sdM * sdM) * _GlassShellStreakMirror) * saturate(nVS.z) * _GlassShellStreakIntensity;
        half3 spotH  = (half3)normalize(normalize(_GlassShellSpotDir.xyz) + float3(0, 0, 1));
        half  spot   = pow(saturate(dot(nVS, spotH)), _GlassShellSpotPower) * _GlassShellSpotIntensity;
        color  = lerp(color, _GlassShellSoftRimColor.rgb, saturate(soft));
        // Arc: band at a fixed view-space normal Y, fading sideways; on a dome it follows the curve as a bent line.
        // Bend lowers the band toward the object's sides (object X squared), so a straight rounded edge still
        // gets a bowed reflection.
        half  arcPos = _GlassShellArcPos + _GlassShellArcBend * (half)(input.positionOS.x * input.positionOS.x);
        half  ad     = (nVS.y - arcPos) / _GlassShellArcWidth;
        half  ax     = nVS.x / _GlassShellArcLength;
        half  arc    = exp(-ad * ad) * exp(-ax * ax) * saturate(nVS.z) * _GlassShellArcIntensity;
        streak      += arc;
        color += _GlassShellStreakColor.rgb * streak + spot;
        alpha  = saturate(alpha + soft * _GlassShellSoftRimColor.a + streak * _GlassShellStreakColor.a + spot);
    }
#endif

    color  = MixFog(color, input.fogFactor);
    return half4(color, alpha);
}

#endif
