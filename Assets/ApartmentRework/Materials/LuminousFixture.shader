Shader "Are You Sure/Luminous Fixture"
{
    Properties
    {
        [MainTexture] _BaseMap("Surface", 2D) = "white" {}
        [MainColor] _BaseColor("Surface tint", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = 0.32
        _Metallic("Metallic", Range(0,1)) = 0
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _OcclusionMap("Occlusion", 2D) = "white" {}
        _OcclusionStrength("Occlusion strength", Float) = 1
        _LampRadiance("Lamp radiance", Vector) = (0,0,0,0)
        _CenterOS("Optical centre", Vector) = (0,0,0,0)
        _AxisOS("Optical axis", Vector) = (0,1,0,0)
        _Radius("Radius in metres", Float) = 0.1
        _HalfHeight("Fabric half height in metres", Float) = 0.1
        _Fabric("Woven shade", Float) = 0
        [HideInInspector] _Cutoff("Cutoff", Float) = 0.5
        [HideInInspector] _Surface("Surface type", Float) = 0
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Name "LampForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float4 _LampRadiance, _CenterOS, _AxisOS;
            float _Radius, _HalfHeight, _Fabric;

            half4 FixturePBR(InputData input, SurfaceData surface)
            {
                float3 axis = normalize(TransformObjectToWorldDir(_AxisOS.xyz));
                float3 offset = input.positionWS - TransformObjectToWorld(_CenterOS.xyz);
                float height = dot(offset, axis);
                float3 lateral = offset - height * axis;
                float radius = length(lateral) / max(.001, _Radius);
                float transmission = lerp(1, .32, smoothstep(.16, 1.02, radius));
                if (_Fabric > .5)
                {
                    float h = height / max(.001, _HalfHeight);
                    float cosine = abs(dot(normalize(lateral + .00001), input.normalWS));
                    float weave = saturate(dot(surface.albedo, float3(.28,.57,.15)) * 2.8);
                    // The pleated shade has 48 folds. Filter the pattern at a distance.
                    float3 local = TransformWorldToObject(input.positionWS) - _CenterOS.xyz;
                    float3 localAxis = normalize(_AxisOS.xyz);
                    float3 tangent = normalize(cross(localAxis, abs(localAxis.x) < .8 ? float3(1,0,0) : float3(0,0,1)));
                    float3 bitangent = cross(localAxis, tangent);
                    float phase = 48 * atan2(dot(local,bitangent),dot(local,tangent));
                    float flutes = .81 + .19 * cos(phase) * saturate(1 - fwidth(phase) / 4);
                    transmission = (.24 + .76 * exp(-2.2 * h * h)) * lerp(.48,1,cosine*cosine) * lerp(.66,1,weave) * flutes;
                }
                surface.emission = _LampRadiance.rgb * transmission;
                return UniversalFragmentPBR(input, surface);
            }

            #define UniversalFragmentPBR(input, surface) FixturePBR(input, surface)
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    FallBack Off
}
