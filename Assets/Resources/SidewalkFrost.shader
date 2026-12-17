Shader "Mahalle/SidewalkFrost"
{
    Properties { _Coverage ("Kar kalınlığı", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Coverage;
            CBUFFER_END
            struct Output { float4 position : SV_POSITION; float2 world : TEXCOORD0; };
            Output Vertex(float3 position : POSITION)
            {
                Output output;
                float3 world = TransformObjectToWorld(position);
                output.position = TransformWorldToHClip(world);
                output.world = world.xz;
                return output;
            }
            half4 Fragment(Output input) : SV_Target
            {
                float bands = sin(input.world.x * 2.8 + sin(input.world.y * 1.6)) *
                    sin(input.world.y * 2.2 + sin(input.world.x * 0.9));
                float patches = smoothstep(0.05, 0.7, bands + _Coverage * .85);
                return half4(.82, .88, .92, patches * _Coverage * .7);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
