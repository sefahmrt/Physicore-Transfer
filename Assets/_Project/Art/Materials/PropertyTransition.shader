Shader "Puzzy/PropertyTransition"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _TargetColor ("Target Color", Color) = (1,1,1,1)
        _HitPoint ("Hit Point", Vector) = (0,0,0,0)
        _TransitionRadius ("Transition Radius", Float) = 0
        _EdgeWidth ("Edge Width", Float) = 0.25
        _EdgeGlowColor ("Edge Glow Color", Color) = (1,1,1,1)
        _InvertDirection ("Invert Direction", Float) = 0
        _BaseEmission ("Base Emission", Float) = 0
        _TargetEmission ("Target Emission", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            // Global deger: SettingsManager parlaklik ayarini buraya yazar.
            // Per-material degil, bu yuzden UnityPerMaterial buffer'inin disinda.
            float _PuzzyBrightness;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _TargetColor;
                float4 _HitPoint;
                float _TransitionRadius;
                float _EdgeWidth;
                half4 _EdgeGlowColor;
                float _InvertDirection;
                float _BaseEmission;
                float _TargetEmission;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 baseCol = texColor.rgb * _BaseColor.rgb;
                half3 targetCol = texColor.rgb * _TargetColor.rgb;

                float dist = distance(input.positionWS, _HitPoint.xyz);
                float mask = 1.0 - smoothstep(_TransitionRadius - _EdgeWidth, _TransitionRadius, dist);

                if (_InvertDirection > 0.5)
                {
                    mask = 1.0 - mask;
                }

                float edgeBand = smoothstep(_TransitionRadius - _EdgeWidth, _TransitionRadius - (_EdgeWidth * 0.4), dist)
                               * (1.0 - smoothstep(_TransitionRadius - (_EdgeWidth * 0.4), _TransitionRadius, dist));

                half3 albedo = lerp(baseCol, targetCol, mask);
                half emissionStrength = lerp(_BaseEmission, _TargetEmission, mask);
                half3 glow = _EdgeGlowColor.rgb * edgeBand * 1.4;

                // Global deger hic set edilmediyse (0) parlaklik 1 kabul edilir.
                float brightness = _PuzzyBrightness > 0.001 ? _PuzzyBrightness : 1.0;
                half3 ambient = half3(0.28, 0.28, 0.32) * brightness;

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half NdotL = saturate(dot(normalize(input.normalWS), mainLight.direction));
                half3 lighting = mainLight.color * mainLight.shadowAttenuation * NdotL + ambient;

                half3 emission = albedo * emissionStrength;
                return half4(albedo * lighting + glow + emission, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}