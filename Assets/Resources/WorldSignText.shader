Shader "Mahalle/WorldSignText"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Name "WorldSign"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZTest LEqual
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 position : POSITION;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 texcoord : TEXCOORD0;
                half4 color : COLOR;
            };

            Interpolators Vertex(Attributes input)
            {
                Interpolators output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.texcoord = input.texcoord;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Interpolators input) : SV_Target
            {
                half coverage = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.texcoord).a;
                return half4(input.color.rgb, input.color.a * coverage);
            }
            ENDHLSL
        }
    }

    Fallback Off
}