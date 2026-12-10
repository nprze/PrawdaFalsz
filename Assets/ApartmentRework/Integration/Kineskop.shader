Shader "AreYouSure/CRT Video Front"
{
 Properties { _BaseMap("Obraz",2D)="black"{} _ScreenAspect("Proporcje szkła",Float)=1.33 _ImageAspect("Proporcje obrazu",Float)=1.7778 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+2" }
 Pass {
 Name "Obraz"
 Cull Back ZWrite On
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
 CBUFFER_START(UnityPerMaterial)
 float _ScreenAspect, _ImageAspect;
 CBUFFER_END
 struct Input { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
 struct Output { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
 Output Vert(Input v){Output o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv;return o;}
 half4 Frag(Output i):SV_Target {
 float ratio=_ImageAspect/max(_ScreenAspect,.01);
 float2 p=(i.uv-.5)*float2(max(1,1/ratio),max(1,ratio))+.5;
 if(any(p<0)||any(p>1))return half4(.003,.004,.004,1);
 return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p).rgb,1);
 }
 ENDHLSL
 }
 }
}
