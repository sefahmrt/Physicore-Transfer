Shader "Puzzy/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.15, 0.78, 0.95, 0.42)
        _DeepColor ("Deep Color", Color) = (0.04, 0.35, 0.68, 0.68)
        _FoamColor ("Foam / Highlight Color", Color) = (0.85, 0.97, 1.0, 0.85)
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _WaveScale ("Wave Scale", Float) = 4.5
        _WaveStrength ("Wave Displacement", Float) = 0.035
        _FresnelPower ("Fresnel Power", Float) = 2.4
        _NormalStrength ("Wave Normal Strength", Float) = 1.5
        _SpecularPower ("Specular Sharpness", Float) = 120
        _SpecularStrength ("Specular Strength", Float) = 0.8
        _ImpactSpeed ("Ripple Speed", Float) = 2.4
        _ImpactFrequency ("Ripple Frequency", Float) = 8
        _ImpactDecay ("Ripple Decay", Float) = 1.5
        _ImpactSpread ("Ripple Spread Falloff", Float) = 1.2
        _ImpactSharpness ("Ripple Ring Sharpness", Float) = 2.4
        _ImpactNormalStrength ("Ripple Normal Strength", Float) = 1.2
        _ImpactFoam ("Ripple Crest Foam", Float) = 8
        _TransitionEdgeWidth ("Transition Edge Width", Float) = 0.16
        [HideInInspector] _BaseBlockColor ("Base Block Color", Color) = (0.75, 0.75, 0.78, 1.0)
        [HideInInspector] _TransitionProgress ("Transition Progress", Range(0, 1)) = 1
        [HideInInspector] _TransitionOrigin ("Transition Origin", Vector) = (0, 0, 0, 0)
        [HideInInspector] _TransitionRadius ("Transition Radius", Float) = 2
        [HideInInspector] _TransitionDirection ("Transition Direction", Float) = 1
        [HideInInspector] _Slosh ("Slosh", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Agitation ("Agitation", Float) = 0
        [HideInInspector] _DeformAxis ("Deform Axis", Vector) = (0, 1, 0, 0)
        [HideInInspector] _DeformAmount ("Deform Amount", Float) = 0
        [HideInInspector] _BoundsCenter ("Bounds Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _BoundsExtents ("Bounds Extents", Vector) = (0.5, 0.5, 0.5, 0)
        [HideInInspector] _Impact0 ("Impact 0", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Impact1 ("Impact 1", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Impact2 ("Impact 2", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Impact3 ("Impact 3", Vector) = (0, 0, 0, 0)
        [HideInInspector] _ImpactTimes ("Impact Start Times", Vector) = (-1000, -1000, -1000, -1000)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        HLSLINCLUDE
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
                float4 positionHCS : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 objectPos : TEXCOORD2;
                float3 baseWorldPos : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveScale;
                float _WaveStrength;
                float _FresnelPower;
                float _NormalStrength;
                float _SpecularPower;
                float _SpecularStrength;
                float _ImpactSpeed;
                float _ImpactFrequency;
                float _ImpactDecay;
                float _ImpactSpread;
                float _ImpactSharpness;
                float _ImpactNormalStrength;
                float _ImpactFoam;
                float _TransitionEdgeWidth;
                half4 _BaseBlockColor;
                float _TransitionProgress;
                float4 _TransitionOrigin;
                float _TransitionRadius;
                float _TransitionDirection;
                float4 _Slosh;
                float _Agitation;
                float4 _DeformAxis;
                float _DeformAmount;
                float4 _BoundsCenter;
                float4 _BoundsExtents;
                float4 _Impact0;
                float4 _Impact1;
                float4 _Impact2;
                float4 _Impact3;
                float4 _ImpactTimes;
            CBUFFER_END

            float WavePattern(float3 p, float t)
            {
                float w1 = sin(p.x * _WaveScale + t * _WaveSpeed) * cos(p.z * _WaveScale - t * _WaveSpeed * 0.8);
                float w2 = sin((p.x + p.z) * (_WaveScale * 1.7) - t * (_WaveSpeed * 1.3)) * 0.5;
                float w3 = cos((p.x - p.z) * (_WaveScale * 2.3) + t * (_WaveSpeed * 0.9)) * 0.25;
                return (w1 + w2 + w3) / 1.75;
            }

            float SurfaceWave(float3 p, float3 n, float t)
            {
                float3 w = pow(abs(n), 4);
                w /= max(w.x + w.y + w.z, 0.0001);
                return w.y * WavePattern(p, t)
                     + w.x * WavePattern(float3(p.z, 0, p.y), t)
                     + w.z * WavePattern(float3(p.x, 0, p.y), t);
            }

            float ImpactRing(float3 p, float4 impact, float startTime, float t)
            {
                float age = t - startTime;
                float live = step(0.00001, impact.w) * step(0.0, age);
                float d = distance(p, impact.xyz);
                float x = d - age * _ImpactSpeed;
                float packet = exp(-x * x * _ImpactSharpness);
                float wave = -cos(x * _ImpactFrequency);
                float amplitude = impact.w * exp(-age * _ImpactDecay) / (1.0 + d * _ImpactSpread);
                return wave * packet * amplitude * live;
            }

            float ImpactField(float3 p, float t)
            {
                return ImpactRing(p, _Impact0, _ImpactTimes.x, t)
                     + ImpactRing(p, _Impact1, _ImpactTimes.y, t)
                     + ImpactRing(p, _Impact2, _ImpactTimes.z, t)
                     + ImpactRing(p, _Impact3, _ImpactTimes.w, t);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 posOS = IN.positionOS.xyz;
                float3 local = (posOS - _BoundsCenter.xyz) / max(_BoundsExtents.xyz, 0.0001);

                float3 axis = normalize(_DeformAxis.xyz + float3(0.0, 0.00001, 0.0));
                float deform = clamp(_DeformAmount, -0.45, 0.45);
                float along = dot(posOS - _BoundsCenter.xyz, axis);
                float3 radial = (posOS - _BoundsCenter.xyz) - axis * along;

                float contactBias = saturate(1.0 - max(0.0, along / max(length(_BoundsExtents.xyz), 0.001)));
                float stretchAlong = 1.0 - deform;
                float bulgeRadial = rsqrt(max(stretchAlong, 0.25));
                float spreadBoost = lerp(1.0, bulgeRadial, 0.65 + 0.35 * contactBias);

                float3 deformedOS = _BoundsCenter.xyz + axis * (along * stretchAlong) + radial * spreadBoost;

                float3 worldPos = TransformObjectToWorld(deformedOS);
                float3 worldNormal = TransformObjectToWorldNormal(IN.normalOS);
                float3 baseWorldPos = worldPos;

                float3 dir = normalize(local + 0.00001);
                float3 worldDir = TransformObjectToWorldNormal(dir);

                float ripple = SurfaceWave(baseWorldPos, worldDir, _Time.y);
                float topWeight = 0.35 + 0.65 * saturate(worldDir.y);
                float displacement = ripple * _WaveStrength * (1.0 + _Agitation * 1.5)
                                   + ImpactField(baseWorldPos, _Time.y) * topWeight;
                worldPos += worldDir * displacement * saturate(_TransitionProgress);

                float3 sloshDir = _Slosh.xyz / max(length(_Slosh.xyz), 0.0001);
                float side = dot(worldDir, sloshDir);
                worldPos += _Slosh.xyz * (0.4 + 0.6 * saturate(side)) * saturate(_TransitionProgress);

                OUT.positionHCS = TransformWorldToHClip(worldPos);
                OUT.worldPos = worldPos;
                OUT.worldNormal = worldNormal;
                OUT.objectPos = local;
                OUT.baseWorldPos = baseWorldPos;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float3 normal = normalize(IN.worldNormal);
                float3 viewDir = normalize(_WorldSpaceCameraPos - IN.worldPos);

                float dist = distance(IN.baseWorldPos, _TransitionOrigin.xyz);
                float normalizedDist = dist / max(_TransitionRadius, 0.001);
                float front = _TransitionProgress * (1.0 + _TransitionEdgeWidth);
                float signedDelta = _TransitionDirection >= 0.0
                    ? (front - normalizedDist)
                    : (normalizedDist - (1.0 + _TransitionEdgeWidth - front));
                float coverage = smoothstep(0.0, max(_TransitionEdgeWidth, 0.001), signedDelta);
                float edgeBand = smoothstep(0.0, _TransitionEdgeWidth * 0.5, signedDelta)
                               * (1.0 - smoothstep(_TransitionEdgeWidth * 0.5, _TransitionEdgeWidth, signedDelta));

                if (_TransitionProgress >= 0.9999)
                {
                    coverage = 1.0;
                    edgeBand = 0.0;
                }

                const float e = 0.02;
                float3 n0 = normal;
                float h = SurfaceWave(IN.baseWorldPos, n0, t);
                float3 grad = float3(
                    SurfaceWave(IN.baseWorldPos + float3(e, 0, 0), n0, t) - h,
                    SurfaceWave(IN.baseWorldPos + float3(0, e, 0), n0, t) - h,
                    SurfaceWave(IN.baseWorldPos + float3(0, 0, e), n0, t) - h) / e;
                grad -= n0 * dot(grad, n0);

                const float ei = 0.03;
                float impactWeight = 0.35 + 0.65 * saturate(n0.y);
                float hi = ImpactField(IN.baseWorldPos, t);
                float3 gradImpact = float3(
                    ImpactField(IN.baseWorldPos + float3(ei, 0, 0), t) - hi,
                    ImpactField(IN.baseWorldPos + float3(0, ei, 0), t) - hi,
                    ImpactField(IN.baseWorldPos + float3(0, 0, ei), t) - hi) / ei;
                gradImpact -= n0 * dot(gradImpact, n0);

                normal = normalize(n0
                    - grad * _WaveStrength * _NormalStrength * (1.0 + _Agitation)
                    - gradImpact * impactWeight * _ImpactNormalStrength);

                float ripple = h;
                float caustic = smoothstep(0.35, 0.85, ripple * 0.5 + 0.5);

                float fresnel = pow(1.0 - saturate(abs(dot(normal, viewDir))), _FresnelPower);
                half4 waterCol = lerp(_ShallowColor, _DeepColor, fresnel * 0.75);

                float3 a = abs(IN.objectPos);
                float edge = max(max(min(a.x, a.y), min(a.y, a.z)), min(a.x, a.z));
                float borderFoam = smoothstep(0.88, 0.99, edge);

                float topFoam = caustic * (0.3 + 0.2 * _Agitation);
                float impactFoam = saturate(abs(hi) * impactWeight * _ImpactFoam);
                float foamMask = saturate(borderFoam * 0.75 + topFoam + fresnel * 0.35 + impactFoam);

                half3 waterRGB = lerp(waterCol.rgb, _FoamColor.rgb, foamMask);
                half waterAlpha = saturate(lerp(waterCol.a, _FoamColor.a, foamMask * 0.6));

                Light mainLight = GetMainLight();
                float3 halfDir = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(normal, halfDir)), _SpecularPower) * _SpecularStrength;
                waterRGB += mainLight.color * spec;
                waterAlpha = saturate(waterAlpha + spec);

                float ndotl = saturate(dot(normalize(IN.worldNormal), mainLight.direction)) * 0.55 + 0.45;
                half3 solidRGB = _BaseBlockColor.rgb * ndotl;

                half3 finalRGB = lerp(solidRGB, waterRGB, coverage);
                finalRGB = lerp(finalRGB, _FoamColor.rgb, saturate(edgeBand * 1.35));
                half finalAlpha = lerp(1.0, waterAlpha, coverage);

                return half4(finalRGB, finalAlpha);
            }
        ENDHLSL

        Pass
        {
            Name "DepthMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragDepth
            half4 fragDepth(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            ENDHLSL
        }
    }
}