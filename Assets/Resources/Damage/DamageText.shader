Shader "Fantasy/DamageText"
{
    // 데미지 숫자용: 알파 혼합, 깊이 검사 없이 항상 맨 앞에 그린다.
    Properties { [PerRendererData] _MainTex("Sprite", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            // Unity 6 의 SpriteRenderer 색은 정점 색이 아니라 unity_SpriteColor 로 들어온다
            V vert(A i) { V o; SetUpSpriteInstanceProperties(); o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c * unity_SpriteColor; return o; }
            half4 frag(V i) : SV_Target { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c; }
            ENDHLSL
        }
    }
}
