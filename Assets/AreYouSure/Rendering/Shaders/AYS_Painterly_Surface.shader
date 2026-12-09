Shader "AYS_Painterly_Surface"
{
    Properties
    {
        [MainTexture] _BaseMap("Base map",2D)="white" {}
        [MainColor] _BaseColor("Base color",Color)=(1,1,1,1)
        _Metallic("Metallic",Range(0,1))=0
        [NoScaleOffset] _MetallicGlossMap("Metallic (R) / smoothness (A)",2D)="white" {}
        [Normal] _BumpMap("Baked surface normal",2D)="bump" {}
        _Smoothness("Smoothness",Range(0,1))=.25
        _OcclusionStrength("Ambient occlusion",Range(0,1))=1
        [HDR] _EmissionColor("Emission",Color)=(0,0,0,0)
        _EmissionMap("Emission map",2D)="white" {}
        _DetailAlbedoMapScale("Surface grain",Range(0,1))=.15
        _DetailNormalMapScale("Pattern family",Float)=0
        _Parallax("Tile or plank width",Float)=.3
        [HideInInspector] _Cutoff("Cutoff",Float)=.5
        [HideInInspector] _Surface("Surface",Float)=0
        [HideInInspector] _Cull("Cull",Float)=2
        [HideInInspector] _ZWrite("Depth write",Float)=1
        [HideInInspector] _BumpScale("Normal strength",Float)=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "AYSForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ FOG_LINEAR

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _AYSStyle, _AYSSoftness, _AYSContrast, _AYSAmbient, _AYSShadowStrength;
            float _AYSDither, _AYSEdge, _AYSEdgeWidth, _AYSGrain, _AYSToneMode;
            float _AYSDitherSize, _AYSDitherTone, _AYSPaintSaturation;
            float4 _AYSShadowTint, _AYSMidTint, _AYSHighlightTint;

            float PigmentHash(float3 cell)
            {
                cell=frac(cell*.1031);
                cell+=dot(cell,cell.yxz+33.33);
                return frac((cell.x+cell.y)*cell.z);
            }

            float Pigment(float3 p)
            {
                float2 brush=float2(dot(p,float3(.77,.43,.42)),dot(p,float3(-.29,.74,.57)))*13;
                float2 cell=floor(brush);
                float2 f=frac(brush);
                f=f*f*(3-2*f);
                float a=lerp(PigmentHash(float3(cell,1)),PigmentHash(float3(cell+float2(1,0),1)),f.x);
                float b=lerp(PigmentHash(float3(cell+float2(0,1),1)),PigmentHash(float3(cell+1,1)),f.x);
                float broad=lerp(a,b,f.y)-.5;
                float3 sweep=floor(p*float3(21,8,33));
                float strokes=(PigmentHash(sweep)-.5)*.11;
                float fiber=PigmentHash(floor(p*105))-.5;
                float fade=1-saturate(length(fwidth(p))*68);
                return broad*.65+strokes*fade+fiber*fade*.16;
            }

            float SurfacePattern(float3 p,float3 normal)
            {
                float family=_DetailNormalMapScale;
                float pulp=Pigment(p);
                float wood=sin(72*p.x+40*p.z+2.3*sin(7*p.y+4*p.z)+.68*sin(92*p.x+4*p.y));
                float fabric=sin(134*p.y+48*p.z)*sin(124*p.x-77*p.z);
                float3 n=abs(normal);
                float2 tile=(n.y>.7 ? p.xz : n.x>.7 ? p.zy : p.xy)/max(.06,_Parallax);
                float2 cell=min(frac(tile),1-frac(tile));
                float seam=1-smoothstep(.011,.026+length(fwidth(tile)),min(cell.x,cell.y));
                float accent=family==1 ? wood*.5 : family==2 ? -seam*.63 : family==3 ? fabric*.16 : 0;
                float detail=lerp(.18,.83,saturate(_DetailAlbedoMapScale*2));
                return (pulp+accent)*detail;
            }

            float OrderedDither(float2 viewport)
            {
                float2 cell=fmod(floor(viewport*_ScaledScreenParams.xy/max(1,_AYSDitherSize)),4);
                float2 low=fmod(cell,2);
                float2 high=floor(cell*.5);
                float first=2*low.x+3*low.y-4*low.x*low.y;
                float second=2*high.x+3*high.y-4*high.x*high.y;
                return (first*4+second+.5)/16-.5;
            }

            half4 AYSForwardLighting(InputData inputData, SurfaceData surfaceData)
            {
                float3 p=TransformWorldToObject(inputData.positionWS);
                float pigment=SurfacePattern(p,inputData.normalWS);
                float sat=max(.01,_AYSPaintSaturation);
                surfaceData.albedo=lerp(dot(surfaceData.albedo,float3(.2126,.7152,.0722)).xxx,surfaceData.albedo,sat);
                float3 baseAlbedo=surfaceData.albedo;
                surfaceData.albedo*=1+pigment*_AYSGrain*_AYSStyle*.43;
                inputData.bakedGI*=lerp(1,_AYSAmbient,_AYSStyle);
                half4 result = UniversalFragmentPBR(inputData,surfaceData);
                float3 nonEmissive=max(0,result.rgb-surfaceData.emission);
                float3 luma=float3(.2126,.7152,.0722);
                float ratio=dot(nonEmissive,luma)/max(.035,dot(surfaceData.albedo,luma));
                float tone=log2(1+min(5,ratio)*2)*.44;
                float maskedTone=1-smoothstep(.03,.44,abs(tone-.31));
                float stableDither=OrderedDither(inputData.normalizedScreenSpaceUV)*_AYSDither*.092*lerp(1,maskedTone,_AYSDitherTone);
                float signal=tone+pigment*_AYSGrain*.075+stableDither;
                float softness=max(.022,_AYSSoftness);
                float lower=smoothstep(.34-softness,.34+softness,signal);
                float upper=smoothstep(.62-softness*.8,.62+softness*.8,signal);
                float stepTone=.24+.23*lower+.23*upper;
                float curve=lerp(1,clamp((stepTone+.17)/(tone+.17),.64,1.45),_AYSContrast);
                float3 tint=lerp(lerp(_AYSShadowTint.rgb,_AYSMidTint.rgb,lower),_AYSHighlightTint.rgb,upper);
                float3 illustration=nonEmissive*tint*curve*lerp(1-_AYSShadowStrength*.26,1,lower);
                float flattened=dot(illustration,luma);
                illustration=lerp(illustration,lerp(flattened.xxx,illustration,.64),_AYSToneMode);
                illustration+=baseAlbedo*(1-lower)*_AYSGrain*.024*_AYSShadowTint.rgb;
                float edge=pow(1-saturate(dot(inputData.normalWS,inputData.viewDirectionWS)),max(1,_AYSEdgeWidth));
                illustration*=1-edge*_AYSEdge*saturate(.17+pigment*.15);
                result.rgb=max(0,lerp(nonEmissive,illustration,_AYSStyle)*(1+stableDither*.46))+surfaceData.emission;
                return result;
            }
            #define UniversalFragmentPBR AYSForwardLighting
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Lit/Meta"
    }
    FallBack "Universal Render Pipeline/Lit"
}
