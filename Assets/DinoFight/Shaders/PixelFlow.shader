// Superficie líquida pixelada: agua, lava o hielo roto según sus cuatro colores.
Shader "DinoFight/Pixel Flow"
{
    Properties
    {
        _Deep ("Profundo", Color) = (0.05,0.2,0.4,1)
        _Mid ("Medio", Color) = (0.1,0.4,0.7,1)
        _Light ("Claro", Color) = (0.4,0.8,1,1)
        _Crest ("Cresta", Color) = (1,1,1,1)
        _Pixel ("Píxeles por unidad", Float) = 4
        _Scale ("Escala", Float) = 0.35
        _Speed ("Velocidad", Vector) = (0.25, 0.1, 0, 0)
        _Glow ("Brillo", Range(0, 5)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Deep, _Mid, _Light, _Crest;
            float4 _Speed;
            float _Pixel, _Scale;
            half _Glow;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half fog : TEXCOORD1; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float2 Hash(float2 p)
            {
                p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
                return frac(sin(p) * 43758.5453);
            }

            // Distancia al borde entre las dos celdas más cercanas.
            float Cells(float2 p, float time)
            {
                float2 cell = floor(p), local = frac(p);
                float first = 8, second = 8;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 offset = float2(x, y);
                    float2 seed = Hash(cell + offset);
                    float2 delta = offset + 0.5 + 0.38 * sin(time + 6.2831 * seed) - local;
                    float distance = dot(delta, delta);
                    if (distance < first) { second = first; first = distance; }
                    else second = min(second, distance);
                }
                return sqrt(second) - sqrt(first);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = floor(_Time.y * 8) / 8;
                float2 grid = floor(input.positionWS.xz * _Pixel) / _Pixel;
                float edge = Cells(grid * _Scale + _Speed.xy * time, time * 0.9);
                float swell = Cells(grid * _Scale * 0.37 - _Speed.xy * time * 0.6, time * 0.5);
                half3 color = _Deep.rgb;
                if (swell < 0.45) color = _Mid.rgb;
                if (edge < 0.16) color = _Light.rgb;
                if (edge < 0.055 && swell < 0.6) color = _Crest.rgb;
                return half4(MixFog(color * _Glow, input.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
