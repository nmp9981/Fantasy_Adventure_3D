Shader "Fantasy/FxUnlit"
{
    // 이펙트용 셰이더. 기본은 가산 혼합이고, _DstBlend 를 10 으로 주면 알파 혼합이 된다. 색 = _Color × 버텍스 색, 양면, 깊이 쓰기 없음.
    Properties
    {
        _Color("색", Color) = (1,1,1,1)
        _DstBlend("혼합(1 가산, 10 알파)", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.c = i.c; return o; }
            half4 frag(V i) : SV_Target { return i.c * _Color; }
            ENDHLSL
        }
    }
}
