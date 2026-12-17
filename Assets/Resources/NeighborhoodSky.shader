Shader "Mahalle/Gokyuzu"
{
    Properties
    {
        _Horizon ("Ufuk", Color) = (0.75, 0.84, 0.88, 1)
        _Zenith ("Gökyüzü", Color) = (0.27, 0.49, 0.72, 1)
        _Cloud ("Bulut", Color) = (0.95, 0.96, 0.97, 1)
        _SunDirection ("Güneş yönü", Vector) = (0.50, 0.68, -0.53, 0)
        _SunStrength ("Güneş görünürlüğü", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            fixed4 _Horizon, _Zenith, _Cloud;
            float4 _SunDirection;
            half _SunStrength;

            struct VertexOutput
            {
                float4 position : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            VertexOutput Vert(float4 position : POSITION)
            {
                VertexOutput output;
                output.position = UnityObjectToClipPos(position);
                output.direction = position.xyz;
                return output;
            }

            float Hash(float2 samplePosition)
            {
                samplePosition = frac(samplePosition * float2(0.3183, 0.3679));
                samplePosition += dot(samplePosition, samplePosition + 19.19);
                return frac(samplePosition.x * samplePosition.y);
            }

            float Noise(float2 samplePosition)
            {
                float2 cell = floor(samplePosition);
                float2 f = frac(samplePosition);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), f.x), f.y);
            }

            fixed4 Frag(VertexOutput input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float elevation = saturate(direction.y);
                fixed3 color = lerp(_Horizon.rgb, _Zenith.rgb, pow(elevation, 0.61));
                float2 drift = direction.xz * float2(2.2, 4.0) / (direction.y + 0.30 + saturate(-direction.y));
                float cloud = Noise(drift) * 0.63 + Noise(drift * 2.1 + float2(4.3, 1.5)) * 0.27
                    + Noise(drift * 4.4 + float2(1.1, 9.7)) * 0.10;
                float banks = smoothstep(0.54, 0.75, cloud) * smoothstep(0.015, 0.17, elevation);
                color = lerp(color, _Cloud.rgb, banks * 0.82);
                float sun = saturate(dot(direction, normalize(_SunDirection.xyz)));
                color = lerp(color, fixed3(1.0, 0.93, 0.78), (pow(sun, 36.0) * 0.20
                    + smoothstep(0.9980, 0.9996, sun) * 0.67) * _SunStrength);
                return fixed4(color, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
