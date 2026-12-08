// Toon shader for hidden (Mystery) Ghost Pals, used by Pal_Hidden and its pooled reveal clones.
// Base color: _BaseColor. Shadow and light colors are DERIVED from it in HSV (gamma space):
//   shadow = darker + more saturated, hue pulled toward the nearest of red / blue
//   light  = brighter + slightly desaturated, hue pulled toward the nearest of yellow / cyan
// Ramp: half-lambert (N.L*0.5+0.5) -> shadow | base | light bands with soft edges, lit by a fixed
// camera-relative light (_LightYaw / _LightPitch, frame tilted by _CLViewPitch). Received main light
// shadows pull toward the shadow color. Bottom Gradient: the lower body fades into the shadow color.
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
        _LightBandStrength ("Light Band", Range(0, 1)) = 1
        _ReceiveShadowStrength ("Received Shadow Strength", Range(0, 1)) = 1

        [Space(8)][Header(Bottom Gradient)]
        _BottomGradientStrength ("Strength", Range(0, 1)) = 1
        _BottomGradientHeight ("Height (object units, from the pivot)", Range(0.01, 2.5)) = 1
        _BottomGradientFalloff ("Falloff (1 = linear, higher = tighter to the base)", Range(0.2, 5)) = 1.3
        _BottomGradientDarken ("Extra Darken", Range(0, 1)) = 0.1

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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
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

    Fallback Off
}
