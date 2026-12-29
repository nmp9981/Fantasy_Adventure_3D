Shader "Fantasy/SkyGradient"
{
    // 맵 뒤에 세우는 하늘 판. 아래(지평선)에서 위로 색이 짙어진다.
    Properties
    {
        _Bottom("지평선 색", Color) = (0.85,0.95,1,1)
        _Top("높은 하늘 색", Color) = (0.35,0.65,0.95,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Bottom;
                half4 _Top;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target { return lerp(_Bottom, _Top, smoothstep(0.08, 0.5, i.uv.y)); }
            ENDHLSL
        }
    }
}
