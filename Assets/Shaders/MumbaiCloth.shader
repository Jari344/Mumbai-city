Shader "Mumbai/Cloth"
{
    Properties
    {
        _BaseColor ("Cloth Color", Color) = (0.94, 0.42, 0.12, 1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.16
        _WindRipple ("Micro Wind Ripple", Range(0, 0.05)) = 0.015
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        LOD 200

        Pass
        {
            Name "ForwardCloth"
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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
                float _WindRipple;
            CBUFFER_END

            Varyings vert(Attributes v)
            {
                Varyings o;
                float pin = saturate(1.0 - v.uv.y);
                float shimmer = sin(_Time.y * 7.0 + v.positionOS.x * 18.0 + v.positionOS.y * 14.0) * _WindRipple * pin;
                float3 pos = v.positionOS.xyz + v.normalOS * shimmer;
                VertexPositionInputs p = GetVertexPositionInputs(pos);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fogCoord = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i, half facing : VFACE) : SV_Target
            {
                float3 N = normalize(i.normalWS) * (facing >= 0 ? 1.0 : -1.0);
                Light mainLight = GetMainLight();
                float3 V = normalize(GetCameraPositionWS() - i.positionWS);
                half wrapNdotL = saturate((dot(N, mainLight.direction) + 0.35) / 1.35);
                half backLit = pow(saturate(dot(V, -mainLight.direction)), 2.5) * 0.28;
                half weave = 0.94 + 0.06 * sin(i.uv.x * 120.0) * sin(i.uv.y * 120.0);
                half3 ambient = SampleSH(N);
                half3 col = _BaseColor.rgb * weave * (ambient + mainLight.color * (wrapNdotL + backLit));
                col = MixFog(col, i.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
