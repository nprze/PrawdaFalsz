Shader "Hidden/AreYouSure/InkEdges"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Depth and normal edge accents"
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Ink
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"

            float _AYSInk, _AYSInkWidth;

            half4 Ink(Varyings input) : SV_Target
            {
                float2 uv=input.texcoord;
                half4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                if(_AYSInk<.001) return color;
                float2 px=rcp(_ScaledScreenParams.xy)*clamp(_AYSInkWidth,.60,1.9);
                float depth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                if(depth>32) return color;
                float dx=LinearEyeDepth(SampleSceneDepth(uv+float2(px.x,0)),_ZBufferParams);
                float dy=LinearEyeDepth(SampleSceneDepth(uv+float2(0,px.y)),_ZBufferParams);
                float3 n=SampleSceneNormals(uv);
                float3 nx=SampleSceneNormals(uv+float2(px.x,0));
                float3 ny=SampleSceneNormals(uv+float2(0,px.y));
                float edge=max(smoothstep(.025,.12,max(abs(dx-depth),abs(dy-depth))/max(.8,depth)),
                               smoothstep(.48,.97,max(length(n-nx),length(n-ny)))*.57);
                float3 p=ComputeWorldSpacePosition(uv,SampleSceneDepth(uv),UNITY_MATRIX_I_VP);
                float graphite=.74+.26*sin(dot(p,float3(33.1,81.7,30.2)));
                half3 ink=color.rgb*half3(.40,.37,.31)+half3(.023,.018,.015);
                edge*=graphite;
                return half4(lerp(color.rgb,ink,edge*_AYSInk),color.a);
            }
            ENDHLSL
        }
    }
}
