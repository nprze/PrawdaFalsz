Shader "AYS_DeviceScreen"
{
    Properties
    {
        [MainTexture] _BaseMap("Readable content", 2D) = "white" {}
        [MainColor] _BaseColor("Screen color", Color) = (.3,.39,.39,1)
        _ScreenStrength("Emission multiplier", Range(0,2)) = .65
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Name "ReadableForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _ScreenStrength;
            CBUFFER_END
            struct V { float4 position:POSITION; float2 uv:TEXCOORD0; };
            struct F { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            F vert(V a) { F o; o.position=TransformObjectToHClip(a.position.xyz); o.uv=TRANSFORM_TEX(a.uv,_BaseMap); return o; }
            half4 frag(F a):SV_Target { return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,a.uv).rgb*_BaseColor.rgb*_ScreenStrength,1); }
            ENDHLSL
        }
    }
}
