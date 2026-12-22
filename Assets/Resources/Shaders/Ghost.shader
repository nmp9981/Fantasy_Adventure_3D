Shader "Fantasy/Ghost"
{
    // 유령 셰이더. 원래 색(_BaseColor)을 옅은 하늘빛으로 바꿔 반투명하게 그린다.
    Properties
    {
        _BaseColor("원래 색", Color) = (1,1,1,1)
        _Tint("유령 빛", Color) = (0.78,0.9,1,1)
        _Alpha("불투명도", Range(0,1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _Tint;
                half _Alpha;
            CBUFFER_END
            float4 vert(float4 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p.xyz); }
            half4 frag() : SV_Target { return half4(lerp(_BaseColor.rgb, _Tint.rgb, 0.6), _Alpha); }
            ENDHLSL
        }
    }
}
