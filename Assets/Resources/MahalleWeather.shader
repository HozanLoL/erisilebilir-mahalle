Shader "Mahalle/Hava"
{
    Properties { _Color ("Renk", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent-16" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local __ MAHALLE_WATER
            #pragma multi_compile_local __ MAHALLE_SNOW
            #pragma target 2.0
            #include "UnityCG.cginc"

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            fixed4 _Color;
            Varyings Vert(Input input)
            {
                Varyings output;
                output.pos = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }
            fixed4 Frag(Varyings input) : SV_Target
            {
                #if defined(MAHALLE_WATER)
                float2 coords = input.uv * 2.0 - 1.0;
                float edge = 1.0 - smoothstep(0.76, 1.0, length(coords) +
                    0.035 * sin(coords.x * 11.0) * sin(coords.y * 7.0));
                float ripple = sin((input.uv.x * 17.0 + input.uv.y * 29.0 + sin(input.uv.x * 19.0)) - _Time.y * 2.7);
                float colorRipple = 0.82 + ripple * 0.14;
                return fixed4(_Color.rgb * colorRipple, _Color.a * edge);
                #elif defined(MAHALLE_SNOW)
                float distanceFromCenter = length(input.uv * 2.0 - 1.0);
                return fixed4(_Color.rgb, _Color.a * input.color.a * (1.0 - smoothstep(.2, .95, distanceFromCenter)));
                #else
                float streak = (1.0 - smoothstep(0.25, 0.50, abs(input.uv.x - 0.5))) *
                    smoothstep(0.02, 0.29, input.uv.y) * (1.0 - smoothstep(0.62, 1.0, input.uv.y));
                return fixed4(_Color.rgb * input.color.rgb, _Color.a * input.color.a * streak);
                #endif
            }
            ENDCG
        }
    }
}
