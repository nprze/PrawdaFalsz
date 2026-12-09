Shader "Are You Sure/Dusk Sky"
{
    Properties
    {
        _Zenith("Zenith", Color) = (.064,.101,.174,1)
        _Horizon("Horizon", Color) = (.137,.196,.275,1)
        _Ground("Below horizon", Color) = (.040,.052,.075,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith,_Horizon,_Ground;
            CBUFFER_END
            struct V { float4 position:POSITION; };
            struct F { float4 position:SV_POSITION; float3 ray:TEXCOORD0; };
            F Vert(V input)
            {
                F o;
                o.position=TransformObjectToHClip(input.position.xyz);
                o.ray=input.position.xyz;
                return o;
            }
            half4 Frag(F input):SV_Target
            {
                float y=normalize(input.ray).y;
                float t=saturate(y*1.6);
                return half4(lerp(_Ground.rgb,lerp(_Horizon.rgb,_Zenith.rgb,t),smoothstep(-.30,-.015,y)),1);
            }
            ENDHLSL
        }
    }
}
