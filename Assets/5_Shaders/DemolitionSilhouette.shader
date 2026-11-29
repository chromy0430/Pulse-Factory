Shader "Hidden/PulseFactory/DemolitionSilhouette"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZTest LEqual ZWrite Off
            HLSLPROGRAM
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 MaskVertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }
            half4 MaskFragment() : SV_Target { return 1; }
            ENDHLSL
        }
        Pass
        {
            Cull Off ZTest Always ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Composite
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 Composite(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 delta = fwidth(uv) * 3.0;
                half center = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).r;
                half adjacent = 0;
                [unroll] for (int y = -1; y <= 1; y++)
                {
                    [unroll] for (int x = -1; x <= 1; x++)
                    {
                        float2 direction = float2(x, y);
                        float2 offset = direction * (abs(x) + abs(y) > 1 ? .7071 : 1.0) * delta;
                        adjacent = max(adjacent, SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset).r);
                    }
                }
                half edge = saturate(adjacent - center);
                return half4(1, .46, .19, edge);
            }
            ENDHLSL
        }
    }
}
