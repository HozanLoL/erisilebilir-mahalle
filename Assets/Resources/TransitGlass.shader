Shader "Mahalle/TransitGlass"
{
    Properties
    {
        _Color ("Glass tint", Color) = (.36, .52, .56, .23)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "TransitPane"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            float4 Vertex(float3 position : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(position);
            }
            half4 Fragment() : SV_Target
            {
                return _Color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}