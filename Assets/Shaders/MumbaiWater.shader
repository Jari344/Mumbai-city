Shader "Mumbai/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.06, 0.28, 0.34, 0.88)
        _DeepColor ("Deep Color", Color) = (0.02, 0.08, 0.14, 0.96)
        _NormalMap ("Wave Normal Map", 2D) = "bump" {}
        _WaveSpeed ("Wave Speed", Float) = 0.08
        _WaveHeight ("Wave Height", Float) = 0.32
        _FoamColor ("Foam Color", Color) = (0.85, 0.90, 0.95, 0.75)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        LOD 250

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                float crest : TEXCOORD4;
            };

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MumbaiPlanarReflectionTex); SAMPLER(sampler_MumbaiPlanarReflectionTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float4 _FoamColor;
                float _WaveSpeed;
                float _WaveHeight;
            CBUFFER_END

            float _MumbaiReflectionStrength;

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 worldPos = TransformObjectToWorld(v.positionOS.xyz);
                float t = _Time.y;
                float w1 = sin(worldPos.x * 0.075 + worldPos.z * 0.04 + t * 1.45);
                float w2 = sin(worldPos.x * -0.045 + worldPos.z * 0.095 + t * 1.15);
                float disp = (w1 * 0.6 + w2 * 0.4) * _WaveHeight;
                worldPos.y += disp;

                o.positionWS = worldPos;
                o.positionCS = TransformWorldToHClip(worldPos);
                o.uv = worldPos.xz * 0.018;
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogCoord = ComputeFogFactor(o.positionCS.z);
                o.crest = saturate((disp / max(_WaveHeight, 0.01)) * 0.5 + 0.5);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv1 = i.uv + float2(_Time.y * _WaveSpeed, _Time.y * _WaveSpeed * 0.65);
                float2 uv2 = i.uv * 1.7 + float2(-_Time.y * _WaveSpeed * 0.72, _Time.y * _WaveSpeed * 0.45);
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2));
                half3 N = normalize(float3((n1.x + n2.x) * 0.75, 1.0, (n1.y + n2.y) * 0.75));

                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                half NdotV = saturate(dot(N, V));
                half fresnel = pow(1.0 - NdotV, 3.6);

                Light mainLight = GetMainLight();
                float3 H = normalize(mainLight.direction + V);
                half spec = pow(saturate(dot(N, H)), 140.0) * 2.2;

                half3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, i.crest * 0.55 + fresnel * 0.3);

                // Planar reflection sampling
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                screenUV.xy += N.xz * 0.04;
                half3 refl = SAMPLE_TEXTURE2D(_MumbaiPlanarReflectionTex, sampler_MumbaiPlanarReflectionTex, saturate(screenUV)).rgb;
                float reflMix = saturate((0.2 + fresnel * 0.72) * _MumbaiReflectionStrength);
                half3 color = lerp(baseCol, refl, reflMix) + mainLight.color * spec;

                // Subtle white foam on wave crests
                half foam = smoothstep(0.76, 0.96, i.crest);
                color = lerp(color, _FoamColor.rgb * (0.45 + mainLight.color * 0.6), foam * 0.42);

                color = MixFog(color, i.fogCoord);
                return half4(color, lerp(0.84, 0.97, fresnel));
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
