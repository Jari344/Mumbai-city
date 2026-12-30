Shader "Mumbai/WetRoad"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _MaskMap ("Mask (R:Met G:AO B:Puddle A:Smooth)", 2D) = "white" {}
        _BumpScale ("Normal Scale", Range(0,2)) = 1.0
        _WetnessOverride ("Local Wetness", Range(0,1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 250

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
                float fogCoord : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
            TEXTURE2D(_MumbaiPlanarReflectionTex); SAMPLER(sampler_MumbaiPlanarReflectionTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _BumpScale;
                float _WetnessOverride;
            CBUFFER_END

            float _MumbaiWetness;
            float _MumbaiReflectionStrength;

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = normInputs.normalWS;
                o.tangentWS = float4(normInputs.tangentWS, v.tangentOS.w);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogCoord = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float wetness = saturate(max(_MumbaiWetness, _WetnessOverride));

                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, i.uv);
                half puddleMask = saturate(mask.b * (0.4 + wetness * 1.4) + wetness * 0.25);

                half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale * (1.0 - puddleMask * 0.85));

                // Animated subtle rain ripples in puddles
                float t = _Time.y * 2.8;
                float2 rippleUv = i.positionWS.xz * 0.85;
                float r1 = sin(length(frac(rippleUv) - 0.5) * 34.0 - t * 4.5);
                float r2 = sin(length(frac(rippleUv + 0.37) - 0.5) * 28.0 - t * 3.8 + 1.9);
                float ripple = (r1 + r2) * 0.04 * puddleMask * wetness;
                nTS.xy += float2(ripple, -ripple);
                nTS = normalize(nTS);

                float3 bitangentWS = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                float3x3 tbn = float3x3(i.tangentWS.xyz, bitangentWS, i.normalWS);
                float3 N = normalize(mul(nTS, tbn));
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);

                // Darken wet asphalt
                albedo.rgb *= lerp(1.0, 0.56, saturate(wetness * 0.7 + puddleMask * 0.4));

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half NdotL = saturate(dot(N, mainLight.direction));
                half NdotV = saturate(dot(N, V));
                half fresnel = pow(1.0 - NdotV, 4.0);

                float3 H = normalize(mainLight.direction + V);
                float smoothness = saturate(lerp(mask.a, 0.94, puddleMask * wetness));
                float specPow = exp2(10.0 * smoothness + 1.0);
                half spec = pow(saturate(dot(N, H)), specPow) * (0.25 + puddleMask * 1.4) * mainLight.shadowAttenuation;

                half3 ambient = SampleSH(N) * mask.g;
                half3 lit = albedo.rgb * (ambient + mainLight.color * NdotL * mainLight.shadowAttenuation) + mainLight.color * spec * 0.65;

                // Planar reflection blending for monsoon wet puddles
                float2 screenUV = i.screenPos.xy / max(i.screenPos.w, 0.0001);
                screenUV.xy += nTS.xy * 0.025;
                half3 refl = SAMPLE_TEXTURE2D(_MumbaiPlanarReflectionTex, sampler_MumbaiPlanarReflectionTex, saturate(screenUV)).rgb;
                float reflFactor = saturate(puddleMask * wetness * (0.18 + fresnel * 0.72) * _MumbaiReflectionStrength);
                lit = lerp(lit, refl, reflFactor);

                lit = MixFog(lit, i.fogCoord);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
