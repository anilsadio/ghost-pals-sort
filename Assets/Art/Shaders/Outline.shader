Shader "GhostPalsSort/Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (0.13, 0.07, 0.2, 1)
        _OutlineWidth ("Outline Width (screen, like Pal_Hidden)", Range(0, 5)) = 0.45
        _OutlineDepthPush ("Depth Push (away from camera)", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _OutlineDepthPush;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                // Hull pushed out on screen from the Pal's center (its object origin), a fixed width like Pal_Hidden's
                // outline. The colored Pal mesh has split normals, so a push along the normals broke the hull into
                // strokes; a radial push keeps it whole. It is also pushed away from the camera so it hides behind the
                // body and shows only outside the silhouette.
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(input.positionOS.xyz));
                positionVS.z -= _OutlineDepthPush;
                output.positionCS = TransformWViewToHClip(positionVS);
                float4 centerCS = TransformObjectToHClip(float3(0.0, 0.0, 0.0));
                float2 fromCenter = output.positionCS.xy / output.positionCS.w - centerCS.xy / centerCS.w;
                fromCenter.x *= _ScreenParams.x / _ScreenParams.y;
                float2 offset = normalize(fromCenter + float2(1e-5, 1e-5)) * (_OutlineWidth * 0.01);
                offset.x *= _ScreenParams.y / _ScreenParams.x;
                output.positionCS.xy += offset * output.positionCS.w;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }
}
