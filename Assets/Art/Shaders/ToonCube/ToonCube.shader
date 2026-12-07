// Toon cube for the active (colored) cubes. The base color comes from the gradient LUT only:
// row _ID (1-based, set per object by LutColorId), column _LutU. The shadow and
// light colors are DERIVED from it in HSV (gamma space), so every color gets its own
// darker / lighter version without picking them by hand:
//   shadow = darker + more saturated, hue pulled toward the nearest of red / blue
//            (yellow -> orange, green -> teal-green, red and blue stay themselves)
//   light  = brighter + slightly desaturated, hue pulled toward the nearest of yellow / cyan
// Ramp: half-lambert (N.L*0.5+0.5) -> shadow | base | light bands with soft edges.
// Light direction: Custom Light (fixed, scene independent; camera-relative frame tilted by
// _CLViewPitch; set with the _LightYaw / _LightPitch sliders).
// Received shadows: main light shadow map, pulls the surface to the shadow color. Needs
// an enabled light with shadows.
// AO (_OcclusionMap, uv0) also pulls toward the shadow color instead of gray.
// Bottom Gradient: object-space height mask, fades the lower part of the cube into the
// shadow color (full at the base, gone at _BottomGradientHeight; _BottomGradientFalloff shapes it).
// Length Gradient: object-space axis ramp, one end fades into the shadow color (off by default).
// Side Shade: left-facing surfaces fade to the shadow color.
// Glass (uv0 mask): R lifts the windows to a lighter car color, G draws a rim line, B streaks.
// Normal Map (uv0, tangent space, OpenGL / Y+ as Unity expects): bends N before every shading step
// (ramp, side shade, edge highlight, SH). Keyword _NORMALMAP, off by default, so materials without
// it pay nothing and need no mesh tangents.
// Outline (ToonCubeOutline.hlsl): inverted hull, width constant on screen, colour from a darker tone of the
// LUT row or _OutlineColor; the lit pass writes _OutlineGroup to the stencil so only the outer silhouette
// of a group is outlined. Off by default (_UseOutline). It is an extra pass (one more draw per object).
// Base Color (_BASECOLOR, off by default): a hand-picked _BaseColor replaces the LUT row (LutColorId is
// ignored); shadow / light / outline tones are still derived from it.
// Glass Shell (_GLASSSHELL, off by default): see-through container glass (jar, bottle). The toon-shaded base
// color becomes a thin tinted body (_GlassShellAlpha); toward the silhouette (view fresnel) a deep wall color
// takes over, lighter near the bottom (Base Glow), with a bright line where the wall starts, a white line on
// the very edge and one along the bottom; the Edge Highlight draws an opaque white reflection. Marble GlassToon
// style extras (intensities 0 by default): a smooth white fresnel rim, a vertical view-space streak, an arc
// (a horizontal view-space band that bends along a rounded edge, e.g. the front of a dome) and a
// round spot highlight, all added on top (they add light and opacity). Turning it on in the inspector also switches the
// material to alpha blending, no depth write and the Transparent queue (_SrcBlend / _DstBlend / _ZWrite).
// Surprise ("?" pattern, from marble ToonBox): _QUESTION_ON, off by default. _QuestionIntensity 1 -> 0 reveals
// the object (Wipe: along a wavy line over the _BoxCenter/_BoxExtents box, seen from the camera).
Shader "GhostPalsSort/ToonCube"
{
    Properties
    {
        [Header(Color from LUT)]
        [NoScaleOffset] _Gradient ("Gradient LUT", 2D) = "white" {}
        _LutU ("LUT Column (base color)", Range(0, 1)) = 0.75
        _ID ("ID (1-based LUT row; LutColorId overrides)", Float) = 1
        [ToggleUI] _IdFromMaterial ("Colour ID From Material (art scene: no per-object LutColorId)", Float) = 0
        [Toggle(_BASECOLOR)] _UseBaseColor ("Use Base Color (ignore LUT / LutColorId)", Float) = 0
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

        [Space(8)][Header(Color Texture  uv0  multiplies the LUT color)]
        [ToggleUI] _UseColorTex ("Use Color Texture", Float) = 0
        _ColorTex ("Color Texture", 2D) = "white" {}
        _ColorTexStrength ("Strength", Range(0, 1)) = 1
        [ToggleUI] _ColorTexKeepPaint ("Painted Texels Keep Their Colour (alpha = painted; alpha 0 takes the base color)", Float) = 0
        _ColorTexDarkSaturate ("Dark Texels Saturate", Range(0, 1)) = 0
        _ColorTexDarkHueShift ("Dark Texels Hue Shift (toward red/blue)", Range(0, 0.2)) = 0
        [ToggleUI] _ColorTexAlphaOpacity ("Opacity From Texture Alpha (Glass Shell body opacity x texture alpha)", Float) = 0

        [Space(8)][Header(Ice Crack  staged crack drawn over the Color Texture  same names as SpriteCrack)]
        [Toggle(_ICECRACK)] _UseIceCrack ("Enable", Float) = 0
        _CrackStage ("Crack Stage (0 = none, 3 = most; the game drives it)", Range(0, 3)) = 0
        [NoScaleOffset] _CrackTex1 ("Crack Stage 1", 2D) = "black" {}
        [NoScaleOffset] _CrackTex2 ("Crack Stage 2", 2D) = "black" {}
        [NoScaleOffset] _CrackTex3 ("Crack Stage 3", 2D) = "black" {}
        _CrackCentre ("Centre (Color Texture UV)", Vector) = (0.5, 0.5, 0, 0)
        _CrackSize ("Size (fraction of the Color Texture width)", Range(0.05, 1.5)) = 0.6
        [ToggleUI] _CrackFlipY ("Flip Vertically", Float) = 0
        _CrackWhiten ("Whiten Lines (0 = drawing's own colours, 1 = white)", Range(0, 1)) = 1
        _CrackOpacity ("Line Opacity", Range(0, 3)) = 1

        [Space(8)][Header(Glass  uv0 mask  R glass  G rim line  B streaks)]
        [ToggleUI] _UseGlass ("Use Glass", Float) = 0
        _GlassMask ("Glass Mask", 2D) = "black" {}
        _GlassLighten ("Glass Lighten (toward white)", Range(0, 1)) = 0.35
        _GlassTint ("Glass Tint", Color) = (0.75, 0.92, 1, 1)
        _GlassTintStrength ("Glass Tint Strength", Range(0, 1)) = 0.25
        _GlassLineWhiteness ("Line Whiteness (light car color to white)", Range(0, 1)) = 0.7
        _GlassRimStrength ("Rim Line", Range(0, 1)) = 0.9
        _GlassStreakStrength ("Streaks", Range(0, 1)) = 0.45

        [Space(8)][Header(Glass Shell  see through container glass)]
        [Toggle(_GLASSSHELL)] _UseGlassShell ("Enable (switches to transparent)", Float) = 0
        _GlassShellAlpha ("Body Opacity (above 1 thickens texture alpha)", Range(0, 2)) = 0.35
        _GlassShellRimColor ("Wall Color (thick glass toward the silhouette)", Color) = (0.1, 0.16, 0.5, 1)
        _GlassShellRimWidth ("Wall Width", Range(0, 1)) = 0.3
        _GlassShellRimSoftness ("Wall Softness", Range(0.001, 1)) = 0.15
        _GlassShellRimOpacity ("Wall Opacity", Range(0, 1)) = 0.9
        _GlassShellBaseColor ("Base Glow Color (wall lightens toward the bottom)", Color) = (0.45, 0.72, 1, 1)
        _GlassShellBaseHeight ("Base Glow Height (object units from the pivot)", Float) = 0.4
        _GlassShellInnerLineColor ("Inner Line Color (where the wall starts)", Color) = (0.55, 0.8, 1, 1)
        _GlassShellInnerLineWidth ("Inner Line Width", Range(0, 0.3)) = 0.04
        _GlassShellLineWidth ("Outer Line Width (white line on the very edge)", Range(0, 0.5)) = 0.06
        _GlassShellLineColor ("Outer Line Color", Color) = (0.85, 0.95, 1, 1)
        _GlassShellBaseLineWidth ("Bottom Line Height (object units; outer line color)", Float) = 0.05
        _GlassShellSoftRimColor ("Soft Rim Color (smooth white fresnel, adds light and opacity)", Color) = (0.95, 0.97, 1, 1)
        _GlassShellSoftRimPower ("Soft Rim Power (higher = thinner)", Range(0.5, 8)) = 2.5
        _GlassShellSoftRimIntensity ("Soft Rim Intensity", Range(0, 2)) = 0
        _GlassShellStreakColor ("Streak Color (vertical reflection band)", Color) = (1, 1, 1, 1)
        _GlassShellStreakPos ("Streak Position (view normal X, - = left)", Range(-1, 1)) = -0.55
        _GlassShellStreakWidth ("Streak Width", Range(0.01, 0.5)) = 0.12
        _GlassShellStreakIntensity ("Streak Intensity", Range(0, 2)) = 0
        _GlassShellStreakMirror ("Mirror Streak Strength (same band at +Position, for a half mirrored with scale -1; 0 = off)", Range(0, 3)) = 0
        _GlassShellArcPos ("Arc Position (view normal Y, - = toward the screen bottom)", Range(-1, 1)) = -0.35
        _GlassShellArcWidth ("Arc Width", Range(0.01, 0.5)) = 0.06
        _GlassShellArcLength ("Arc Length (sideways reach, view normal X)", Range(0.05, 1)) = 0.5
        _GlassShellArcIntensity ("Arc Intensity (reflection along a rounded edge, streak color)", Range(0, 2)) = 0
        _GlassShellArcBend ("Arc Bend (ends drop toward the screen bottom; per object X squared)", Range(-1, 1)) = 0
        _GlassShellSpotDir ("Spot Light Dir (view space)", Vector) = (-0.5, 0.6, 1, 0)
        _GlassShellSpotPower ("Spot Sharpness", Range(2, 256)) = 40
        _GlassShellSpotIntensity ("Spot Intensity", Range(0, 2)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull (Off = also draw the far wall)", Float) = 2
        [HideInInspector] _SrcBlend ("__src", Float) = 1
        [HideInInspector] _DstBlend ("__dst", Float) = 0
        [HideInInspector] _ZWrite ("__zw", Float) = 1

        [Space(8)][Header(Normal Map  uv0  tangent space)]
        [Toggle(_NORMALMAP)] _UseNormalMap ("Use Normal Map", Float) = 0
        [Normal][NoScaleOffset] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Strength", Range(0, 2)) = 1

        [Space(8)][Header(Shadow Color (derived from Base))]
        _ShadowDarken ("Darken", Range(0, 1)) = 0.22
        _ShadowSaturate ("Saturate", Range(0, 1)) = 0.15
        _ShadowHueShift ("Hue Shift (to red or blue)", Range(0, 0.2)) = 0.04

        [Space(8)][Header(Light Color (derived from Base))]
        _LightBrighten ("Brighten", Range(0, 1)) = 0.15
        _LightDesaturate ("Desaturate", Range(0, 1)) = 0.2
        _LightHueShift ("Hue Shift (to yellow or cyan)", Range(0, 0.2)) = 0.03

        [Space(8)][Header(Ramp)]
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.2
        _ShadowSmoothness ("Shadow Smoothness", Range(0.001, 1)) = 0.3
        _LightThreshold ("Light Threshold", Range(0, 1)) = 0.82
        _LightSmoothness ("Light Smoothness", Range(0.001, 1)) = 0.12
        _ReceiveShadowStrength ("Received Shadow Strength", Range(0, 1)) = 1

        [Space(8)][Header(Bottom Gradient)]
        _BottomGradientStrength ("Strength", Range(0, 1)) = 1
        _BottomGradientHeight ("Height (object units, from the cube base)", Range(0.01, 2.5)) = 1
        _BottomGradientFalloff ("Falloff (1 = linear, higher = tighter to the base)", Range(0.2, 5)) = 1.3
        _BottomGradientDarken ("Extra Darken", Range(0, 1)) = 0.1

        [Space(8)][Header(Length Gradient  object space  fades one end into the shadow color)]
        _LengthGradientStrength ("Strength", Range(0, 1)) = 0
        _LengthGradientAxis ("Axis (object space; the gradient runs from Start to End along it)", Vector) = (0, 0, 1, 0)
        _LengthGradientStart ("Start (full shade, object units)", Float) = 1
        _LengthGradientEnd ("End (no shade, object units)", Float) = 0
        _LengthGradientFalloff ("Falloff (1 = linear, higher = tighter to Start)", Range(0.2, 5)) = 1.5
        _LengthGradientUpOnly ("Only Upward Faces", Range(0, 1)) = 1
        _LengthGradientDarken ("Darken (HSV value)", Range(0, 1)) = 0.25
        _LengthGradientSaturate ("Saturate", Range(0, 1)) = 0.35
        _LengthGradientHueShift ("Hue Shift (to red or blue; yellow goes orange)", Range(0, 0.2)) = 0.08

        [Space(8)][Header(Ambient Occlusion)]
        [NoScaleOffset] _OcclusionMap ("AO (uv0)", 2D) = "white" {}
        _OcclusionStrength ("AO Strength", Range(0, 1)) = 1

        [Space(8)][Header(Side Shade)]
        _SideShadeStrength ("Strength (left side)", Range(0, 1)) = 0
        _SideShadeFalloff ("Falloff", Range(0.2, 5)) = 1.5

        [Space(8)][Header(Ambient)]
        _AmbientStrength ("Indirect (SH) Strength", Range(0, 2)) = 0

        [Space(8)][Header(Custom Light)]
        _LightYaw ("Light Left / Right (0 = from top of screen, + = from right)", Range(-180, 180)) = -5
        _LightPitch ("Light Up / Down (0 = grazing, 90 = straight down)", Range(0, 90)) = 40
        _CLViewPitch ("Camera Pitch", Range(0, 90)) = 33.7

        _LightBandStrength ("Light Band (Custom Light edge light)", Range(0, 1)) = 1

        [Space(8)][Header(Edge Highlight  independent of Custom Light)]
        _HighlightStrength ("Strength (opacity)", Range(0, 1)) = 0
        _HighlightWhiteness ("Whiteness (0 = base color, 1 = white)", Range(0, 1)) = 0.6
        _HighlightYaw ("Left / Right (180 = facing camera, + = right)", Range(-180, 180)) = 135
        _HighlightPitch ("Up / Down", Range(-30, 90)) = 20
        _HighlightThickness ("Thickness (deg)", Range(0.5, 45)) = 8
        _HighlightLength ("Length (deg)", Range(0.5, 90)) = 20
        _HighlightSoftness ("Softness", Range(0, 1)) = 0.5

        [Space(8)][Header(Outline)][Toggle] _UseOutline ("Enable", Float) = 0
        _OutlineColor ("Outline Color", Color) = (0.1,0.06,0.2,1)
        [Toggle] _OutlineFromColor ("Colour From Object (darker tone of its LUT row)", Float) = 1
        _OutlineTone ("From Object: LUT Tone (0 = darkest)", Range(0, 1)) = 0.15
        _OutlineDarken ("From Object: Brightness", Range(0, 1)) = 0.85
        _OutlineWidth ("Outline Width", Range(0, 5)) = 0.6
        [IntRange] _OutlineGroup ("Outline Group (objects in one group share one outer outline)", Range(1, 255)) = 1
        [Toggle] _OutlineInside ("Draw Inside The Edge", Float) = 0
        _OutlineInsideHalfSize ("Inside: Cube Half Width (object units)", Float) = 0.65
        [Toggle(_OUTLINE_SMOOTHNORMALS)] _OutlineSmoothNormals ("Smoothed Normals From Vertex Color (hard-edged meshes)", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _OutlineCull ("Cull (Front = classic hull; Off for one-sided meshes)", Float) = 1
        _OutlineRadial ("Radial (push out from the object's centre; for flat icon-like meshes)", Range(0, 1)) = 0
        _OutlineDepthBias ("Depth Bias (pull toward camera, so sprites behind can't cover it)", Range(0, 0.05)) = 0

        [Space(8)][Header(Surprise)][Toggle(_QUESTION_ON)] _UseQuestion ("Enable", Float) = 0
        [NoScaleOffset] _QuestionTex ("Question Pattern", 2D) = "black" {}
        _QuestionTiling ("Pattern Tiling", Vector) = (1,1,0,0)
        _QuestionScroll ("Scroll Speed", Vector) = (0.05,-0.08,0,0)
        _QuestionIntensity ("Surprise Reveal", Range(0,1)) = 1
        [Toggle(_QUESTION_CONTINUOUS)] _QuestionContinuous ("Continuous Across Faces", Float) = 0
        _QuestionContinuousSize ("Continuous Pattern Size (world units)", Range(0.05, 10)) = 1
        [Toggle(_QUESTION_WIPE)] _QuestionWipe ("Wipe From Screen Bottom (reveal)", Float) = 0
        _QuestionWipeEdgeColor ("Wipe Edge Color", Color) = (1, 1, 1, 1)
        _QuestionWipeEdgeWidth ("Wipe Edge Width (share of height)", Range(0, 0.3)) = 0.05
        _QuestionWipeSoftness ("Wipe Softness", Range(0.001, 0.1)) = 0.01
        _QuestionWipeWave ("Wipe Wave Height (share of height)", Range(0, 0.3)) = 0.05
        _QuestionWipeWaveCount ("Wipe Wave Count (across the box)", Range(0, 12)) = 5
        _QuestionWipeWaveSpeed ("Wipe Wave Speed", Range(-10, 10)) = 2
        _QuestionWipeAngle ("Wipe Angle (0 = bottom to top, 180 = top to bottom, + = toward the left)", Range(-180, 180)) = 0
        _BoxCenter ("Wipe Box Center (object space)", Vector) = (0, 0.5, 0, 0)
        _BoxExtents ("Wipe Box Half Size (object space)", Vector) = (0.5, 0.5, 0.5, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "ToonCubeInput.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            // Marks the pixels this object covers, so the outline pass can stay outside them.
            Stencil
            {
                Ref [_OutlineGroup]
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _BASECOLOR
            #pragma shader_feature_local _GLASSSHELL
            #pragma shader_feature_local _ICECRACK
            #pragma shader_feature_local _QUESTION_ON
            #pragma shader_feature_local _QUESTION_CONTINUOUS
            #pragma shader_feature_local _QUESTION_WIPE

            #include "ToonCubeForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            // UniversalForwardOnly is drawn after UniversalForward for each object, so the lit pass
            // has already written the stencil when the outline runs.
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull [_OutlineCull]
            // Outer outline only: skip every pixel already covered by an object of the same group.
            Stencil
            {
                Ref [_OutlineGroup]
                Comp NotEqual
                Pass Keep
            }
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _OUTLINE_SMOOTHNORMALS
            #pragma shader_feature_local _BASECOLOR

            #include "ToonCubeOutline.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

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

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDir = normalize(_LightPosition - positionWS);
            #else
                float3 lightDir = _LightDirection;
            #endif
                output.positionHCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    output.positionHCS.z = min(output.positionHCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    output.positionHCS.z = max(output.positionHCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVert
            #pragma fragment DepthNormalsFrag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS    : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings DepthNormalsVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS    = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthNormalsFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }

    CustomEditor "ToonCubeGUI"
    Fallback Off
}
