// Cielo por franjas con tramado, sol o luna, estrellas y aurora opcional.
Shader "DinoFight/Pixel Sky"
{
    Properties
    {
        _Top ("Arriba", Color) = (0.2,0.4,0.8,1)
        _Middle ("Medio", Color) = (0.6,0.8,1,1)
        _Bottom ("Horizonte", Color) = (1,0.9,0.7,1)
        _SunColor ("Astro", Color) = (1,0.95,0.7,1)
        _SunDirection ("Dirección del astro", Vector) = (0.25,0.25,1,0)
        _SunSize ("Tamaño", Range(0, 0.4)) = 0.09
        _Stars ("Estrellas", Range(0, 1)) = 0
        _Aurora ("Aurora", Color) = (0,0,0,0)
        _Steps ("Franjas", Range(4, 32)) = 12
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Top, _Middle, _Bottom, _SunColor, _Aurora;
            float4 _SunDirection;
            float _SunSize, _Stars, _Steps;
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(41.3, 289.1))) * 45758.5453); }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = normalize(input.direction);
                // Rejilla angular: el cielo también tiene píxeles.
                const float cells = 170;
                float2 plane = view.xy / max(abs(view.z), 0.05);
                float2 id = floor(plane * cells);
                float2 pixel = id / cells;

                float height = saturate(pixel.y * 1.25 + 0.12);
                float checker = fmod(abs(id.x) + abs(id.y), 2) - 0.5;
                float band = floor(height * _Steps + checker * 0.45 + 0.5) / _Steps;
                half3 color = band < 0.4 ? lerp(_Bottom.rgb, _Middle.rgb, band / 0.4) : lerp(_Middle.rgb, _Top.rgb, saturate((band - 0.4) / 0.6));

                float twinkle = step(0.9965, Hash(id)) * step(0.3, frac(Hash(id + 7) + floor(_Time.y * 2) * 0.13));
                color += twinkle * _Stars * saturate(height * 2);

                float wave = sin(pixel.x * 5 + floor(_Time.y * 4) * 0.06) * 0.06 + sin(pixel.x * 11 - floor(_Time.y * 4) * 0.09) * 0.03;
                float curtain = saturate(1 - abs(pixel.y - 0.36 - wave) * 7) * (0.55 + 0.45 * sin(id.x * 0.35));
                color += _Aurora.rgb * floor(curtain * 4) / 4 * _Aurora.a;

                float2 sun = _SunDirection.xy / max(_SunDirection.z, 0.05);
                float distance = length(pixel - sun);
                color = lerp(color, _SunColor.rgb, 0.35 * step(distance, _SunSize * 1.45));
                color = lerp(color, _SunColor.rgb * 1.35, step(distance, _SunSize));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
