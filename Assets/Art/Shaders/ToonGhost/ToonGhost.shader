// Toon shader for hidden (Mystery) Ghost Pals, used by Pal_Hidden and its pooled reveal clones.
// Base color: _BaseColor. Shadow and light colors are DERIVED from it in HSV (gamma space):
//   shadow = darker + more saturated, hue pulled toward the nearest of red / blue
//   light  = brighter + slightly desaturated, hue pulled toward the nearest of yellow / cyan
// Ramp: half-lambert (N.L*0.5+0.5) -> shadow | base | light bands with soft edges, lit by a fixed
// camera-relative light (_LightYaw / _LightPitch, frame tilted by _CLViewPitch). Unshadowed and depth-free (URP's main
// light shadows and depth texture are off), so the shader has only its lit and outline passes.
// Question marks: a scrolling pattern projected on the camera plane covers the body; _QuestionIntensity
// 1 -> 0 wipes the hidden look away along a wavy bright line over the _BoxCenter/_BoxExtents box (top to bottom at
// _QuestionWipeAngle 180); the uncovered part is lit like the Pal's Simple Lit color material in _RevealColor.
// Outline (ToonGhostOutline.hlsl): inverted hull, width constant on screen, flat _OutlineColor. The lit pass
// writes the stencil so only the outer silhouette is outlined (one extra draw per object).
Shader "GhostPalsSort/ToonGhost"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)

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

        [Space(8)][Header(Custom Light)]
        _LightYaw ("Light Left / Right (0 = from top of screen, + = from right)", Range(-180, 180)) = -5
        _LightPitch ("Light Up / Down (0 = grazing, 90 = straight down)", Range(0, 90)) = 40
        _CLViewPitch ("Camera Pitch", Range(0, 90)) = 33.7

        [Space(8)][Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0.1, 0.06, 0.2, 1)
        _OutlineWidth ("Outline Width", Range(0, 5)) = 0.6

        [Space(8)][Header(Question Marks)]
        [NoScaleOffset] _QuestionTex ("Question Pattern", 2D) = "black" {}
        _QuestionSize ("Pattern Size (world units)", Range(0.05, 10)) = 1
        _QuestionScroll ("Scroll Speed", Vector) = (0.05, -0.08, 0, 0)
        _RevealColor ("Reveal Color (set per reveal from the color material)", Color) = (1, 1, 1, 1)
        _QuestionIntensity ("Reveal (1 = hidden, 0 = wiped away)", Range(0, 1)) = 1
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
        #include "ToonGhostInput.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // Marks the pixels this object covers, so the outline pass can stay outside them.
            Stencil
            {
                Ref 1
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "ToonGhostForward.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            // UniversalForwardOnly is drawn after UniversalForward for each object, so the lit pass
            // has already written the stencil when the outline runs.
            Tags { "LightMode" = "UniversalForwardOnly" }
            Cull Off
            // Outer outline only: skip every pixel already covered by a hidden Pal's body.
            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Keep
            }
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma multi_compile_instancing

            #include "ToonGhostOutline.hlsl"
            ENDHLSL
        }
    }

    Fallback Off
}
