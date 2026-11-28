// Nebulosa.shader
// Shader propio (URP) que dibuja una nebulosa animada con ruido fractal (fbm).
// Se usa en un quad grande detras de todo el juego. No depende de la luz.
Shader "StarRush/Nebulosa"
{
    Properties
    {
        _ColorA ("Color de fondo", Color) = (0.02, 0.01, 0.10, 1)
        _ColorB ("Color nebulosa 1", Color) = (0.45, 0.10, 0.65, 1)
        _ColorC ("Color nebulosa 2", Color) = (0.10, 0.45, 0.80, 1)
        _Velocidad ("Velocidad", Float) = 0.03
        _Escala ("Escala", Float) = 3.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _ColorA;
                float4 _ColorB;
                float4 _ColorC;
                float _Velocidad;
                float _Escala;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm (float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    v += amp * valueNoise(p);
                    p = p * 2.02 + 17.3;
                    amp *= 0.5;
                }
                return v;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float t = _Time.y * _Velocidad;
                float2 p = IN.uv * _Escala;
                float n1 = fbm(p + float2(t, t * 0.6));
                float n2 = fbm(p * 1.7 - float2(t * 0.8, t) + 5.2);

                float3 col = _ColorA.rgb;
                col = lerp(col, _ColorB.rgb, smoothstep(0.35, 0.85, n1) * 0.9);
                col = lerp(col, _ColorC.rgb, smoothstep(0.45, 0.90, n2) * 0.7);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
