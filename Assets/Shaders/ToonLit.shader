Shader "Fantasy/ToonLit"
{
    // 2단계 툰 셰이딩: 밝은 면 / 어두운 면 두 단계로 나누고, 채도 높은 색을 유지한다.
    Properties
    {
        [MainTexture] _BaseMap("텍스처", 2D) = "white" {}
        [MainColor]   _BaseColor("색", Color) = (1,1,1,1)
        _ShadeColor("그림자 색", Color) = (0.55,0.5,0.8,1)
        _Threshold("명암 경계", Range(-1,1)) = 0.1
        _Softness("경계 부드러움", Range(0.001,0.2)) = 0.02
        _OutlineWidth("외곽선 두께(m, 0 이면 없음)", Range(0,0.05)) = 0
        _OutlineColor("외곽선 색", Color) = (0.16,0.09,0.08,1)
        _Rim("가장자리 빛", Range(0,1)) = 0
        _Mottle("붓질 얼룩", Range(0,0.3)) = 0
        _Grade("밑동 어둡게", Range(0,0.5)) = 0
        _ShadowStrength("받는 그림자 세기", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Threshold;
                half _Softness;
                float _OutlineWidth;
                half4 _OutlineColor;
                half _Rim;
                half _Mottle;
                half _Grade;
                half _ShadowStrength;
            CBUFFER_END

            struct Attributes { float4 posOS : POSITION; float3 nrmOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 posCS : SV_POSITION; float3 nrmWS : TEXCOORD0; float2 uv : TEXCOORD1; float3 posWS : TEXCOORD2; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.posOS.xyz);
                o.posCS = p.positionCS;
                o.posWS = p.positionWS;
                o.nrmWS = TransformObjectToWorldNormal(i.nrmOS);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            // 월드 좌표 값 잡음: 같은 색 면에 손으로 칠한 듯한 옅은 얼룩을 만든다.
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.posWS));
                float3 n = normalize(i.nrmWS);
                half ndl = dot(n, l.direction);
                half lit = smoothstep(_Threshold - _Softness, _Threshold + _Softness, ndl);
                lit *= lerp(1, l.shadowAttenuation, _ShadowStrength);                      // 그림자도 같은 2단계로 처리
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 shade = albedo * _ShadeColor.rgb;
                half3 col = lerp(shade, albedo * l.color, lit);
                // 위를 보는 면은 하늘빛을 조금 더 받아 밝고, 아래를 보는 면은 살짝 가라앉는다.
                col *= 1 + 0.07 * n.y;
                // 큰 얼룩과 잔 얼룩. 윗면은 xz, 옆면은 xy 평면을 따라 칠한다.
                float2 q = abs(n.y) > 0.5 ? i.posWS.xz : i.posWS.xy;
                col *= 1 + _Mottle * ((Noise(q * 0.55) - 0.5) * 1.4 + (Noise(q * 3.1) - 0.5) * 0.6);
                // 세워진 면의 밑동은 어둡게 해서 땅에 붙어 보이게 한다.
                col *= 1 - _Grade * (1 - abs(n.y)) * saturate(1 - i.posWS.y / 1.8);
                // 가장자리 빛: 실루엣을 따라 밝은 띠를 두른다.
                half facing = saturate(dot(n, normalize(GetWorldSpaceViewDir(i.posWS))));
                col += smoothstep(0.58, 0.82, 1 - facing) * _Rim * (0.25 + 0.75 * lit) * (albedo * 0.5 + 0.5);
                return half4(col, 1);
            }
            ENDHLSL
        }

        // 외곽선: 뒷면만 법선 방향으로 조금 부풀려 그린다. 두께가 0 이면 아무것도 그리지 않는다.
        Pass
        {
            Name "Outline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _ShadeColor;
                half _Threshold;
                half _Softness;
                float _OutlineWidth;
                half4 _OutlineColor;
                half _Rim;
                half _Mottle;
                half _Grade;
                half _ShadowStrength;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; };
            V vert(A i)
            {
                V o;
                if (_OutlineWidth <= 0) { o.p = float4(0, 0, 0, 0); return o; }
                float3 w = TransformObjectToWorld(i.p.xyz) + TransformObjectToWorldNormal(i.n) * _OutlineWidth;
                o.p = TransformWorldToHClip(w);
                return o;
            }
            half4 frag(V i) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; };
            V vert(A i)
            {
                V o;
                float3 w = TransformObjectToWorld(i.p.xyz);
                float3 n = TransformObjectToWorldNormal(i.n);
                o.p = TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection));
                return o;
            }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
