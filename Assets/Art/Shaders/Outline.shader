Shader "GhostPalsSort/Outline"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 0.92, 0.55, 1)
        _OutlineWidth ("Outline Width", Float) = 0.03
        _OutlineDepthPush ("Depth Push (away from camera)", Float) = 0.15
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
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
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                // The inverted hull is pushed away from the camera so it hides behind the body wherever the body is in
                // front (the crease under the arms drew a stray arc across the chest) and only shows at the silhouette.
                float3 positionOS = input.positionOS.xyz + normalize(input.normalOS) * _OutlineWidth;
                float3 positionVS = TransformWorldToView(TransformObjectToWorld(positionOS));
                positionVS.z -= _OutlineDepthPush;
                output.positionCS = TransformWViewToHClip(positionVS);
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
