// Sprites pixel art dentro de un mundo 3D: reciben la luz de la escena, proyectan sombra,
// admiten destello y contorno de color, y escriben profundidad.
Shader "DinoFight/Sprite Lit"
{
    Properties
    {
        [MainTexture] _MainTex ("Sprite", 2D) = "white" {}
        _FlashColor ("Destello", Color) = (1,1,1,0)
        _OutlineColor ("Contorno", Color) = (0,0,0,0)
        _LightInfluence ("Influencia de la luz", Range(0, 1)) = 0.55
        _Boost ("Intensidad", Range(0, 4)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+10" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        float4 _MainTex_TexelSize;
        CBUFFER_START(UnityPerMaterial)
            half4 _FlashColor;
            half4 _OutlineColor;
            half _LightInfluence;
            half _Boost;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
        half Coverage(float2 uv) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a; }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fog

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half4 color : COLOR;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.uv = input.uv;
                output.color = input.color * unity_SpriteColor;
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float2 step = _MainTex_TexelSize.xy;
                half around = max(max(Coverage(input.uv + float2(step.x, 0)), Coverage(input.uv - float2(step.x, 0))),
                                  max(Coverage(input.uv + float2(0, step.y)), Coverage(input.uv - float2(0, step.y))));
                bool isOutline = texel.a < 0.1 && around > 0.5 && _OutlineColor.a > 0.01;
                clip((isOutline ? 1 : texel.a * input.color.a) - 0.05);
                if (isOutline) return half4(MixFog(_OutlineColor.rgb, input.fog), _OutlineColor.a * input.color.a);

                // Sin normales: la luz se toma como si el dinosaurio fuera un volumen redondeado.
                Light main = GetMainLight();
                half3 light = main.color * 0.75 + SampleSH(half3(0, 0.6, -0.8));
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint i = 0u; i < count; i++)
                {
                    Light extra = GetAdditionalLight(i, input.positionWS);
                    light += extra.color * extra.distanceAttenuation * 0.5;
                }
                #endif

                half3 color = texel.rgb * input.color.rgb;
                color = color * lerp(half3(1, 1, 1), light, _LightInfluence) * _Boost;
                color = lerp(color, _FlashColor.rgb * 1.3, _FlashColor.a);
                return half4(MixFog(color, input.fog), texel.a * input.color.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target { clip(Coverage(input.uv) - 0.5); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target { clip(Coverage(input.uv) - 0.5); return 0; }
            ENDHLSL
        }
    }
}
