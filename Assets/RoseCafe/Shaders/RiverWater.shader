// 팔레트 색 위에 은은한 물결만 더한다. 반사와 투명도는 쓰지 않는다 (모바일용).
Shader "RoseCafe/River Water"
{
    Properties
    {
        [MainTexture] _BaseMap("Palette", 2D) = "white" {}
        _Light("Wave Light", Color) = (0.80, 1.0, 0.96, 1)
        _Strength("Wave Strength", Range(0, 0.5)) = 0.13
        _Speed("Speed", Range(0, 2)) = 0.35
        _Bob("Vertical Bob", Range(0, 0.1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Light; half _Strength; half _Speed; half _Bob;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                p.y += sin(_Time.y * 1.3 + p.x * 0.7 + p.z * 0.5) * _Bob;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                float t = _Time.y * _Speed;
                float2 p = i.positionWS.xz;
                float a = sin(p.x * 1.1 + p.y * 1.9 + t * 2.1 + sin(p.y * 0.8 - t) * 1.4);
                float b = sin(p.x * 2.3 - p.y * 1.3 - t * 1.6 + sin(p.x * 0.6 + t * 0.7) * 1.7);
                half wave = smoothstep(0.55, 1.6, a + b) * saturate(i.normalWS.y);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half lit = lerp(0.80, 1.0, saturate(dot(i.normalWS, l.direction)) * l.shadowAttenuation);
                c = lerp(c, _Light.rgb, wave * _Strength) * lit;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
