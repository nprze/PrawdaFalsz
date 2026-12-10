Shader "ARE YOU SURE/Srebrzone lustro"
{
    Properties
    {
        _RoomCube ("Odbicie pomieszczenia", Cube) = "" {}
        _Silver ("Odcień srebra", Color) = (0.95, 0.975, 0.985, 1)
        _RoomWeight ("Waga wnętrza bez lokalnej sondy", Range(0,1)) = 0.78
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Silver"
            Tags { "LightMode"="UniversalForwardOnly" }
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURECUBE(_RoomCube);
            SAMPLER(sampler_RoomCube);
            CBUFFER_START(UnityPerMaterial)
                half4 _Silver;
                half _RoomWeight;
            CBUFFER_END
            struct Geometry { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 clip : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 center : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings Vert(Geometry v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world = TransformObjectToWorld(v.vertex.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.center = TransformObjectToWorld(float3(0,0,0));
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normal);
                float3 v = GetWorldSpaceNormalizeViewDir(i.world);
                float3 ray = reflect(-v,n);
                half3 scene = GlossyEnvironmentReflection(ray,i.world,0.038h,1.0h,GetNormalizedScreenSpaceUV(i.clip));
                float3 right = cross(float3(0,1,0),n);
                right = dot(right,right)>0.0001 ? normalize(right) : float3(1,0,0);
                float3 up = cross(n,right);
                float3 direction = ray + (i.world-i.center)*0.63;
                float3 local = float3(dot(direction,right),dot(direction,up),dot(direction,n));
                half3 room = SAMPLE_TEXTURECUBE_LOD(_RoomCube,sampler_RoomCube,normalize(local),0.45).rgb;
                half weight = _RoomWeight;
                #if defined(_REFLECTION_PROBE_BOX_PROJECTION)
                    if (unity_SpecCube0_ProbePosition.w > 0.5) weight = 0.12h;
                #endif
                return half4(lerp(scene,room,weight)*_Silver.rgb,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
