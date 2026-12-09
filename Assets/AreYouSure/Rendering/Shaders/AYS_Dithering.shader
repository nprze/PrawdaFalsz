Shader "Hidden/AYS/AdvancedDithering"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Style world"
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D_X(_AYSProtectedPixels);
            TEXTURE2D(_AYSNoise);
            float4 _AYSImageSize, _AYSAlgorithm, _AYSLook, _AYSScreen, _AYSRaster;
            float4 _AYSDark, _AYSLight, _AYSLengths, _AYSWeights;

            float Bayer(uint2 p, uint n)
            {
                uint index = ((p.x ^ p.y) & 1u) * 2u + (p.y & 1u);
                if (n >= 4u) index = index * 4u + (((p.x ^ p.y) >> 1u) & 1u) * 2u + ((p.y >> 1u) & 1u);
                if (n >= 8u) index = index * 4u + (((p.x ^ p.y) >> 2u) & 1u) * 2u + ((p.y >> 2u) & 1u);
                return (index + .5) / (n * n) - .5;
            }

            float Blue(uint2 p)
            {
                return LOAD_TEXTURE2D(_AYSNoise, p & 127u).r - .5;
            }

            float3 Perceptual(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return c;
                #else
                    return LinearToSRGB(c);
                #endif
            }

            float3 Linear(float3 c)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                    return c;
                #else
                    return SRGBToLinear(c);
                #endif
            }

            float Luma(float3 c) { return dot(c, float3(.2126, .7152, .0722)); }
            float3 Grade(float3 c)
            {
                float lum = Luma(c);
                c = lerp(lum.xxx, c, _AYSLook.y * (1 - _AYSLook.w));
                return saturate((c - .5) * _AYSLook.z + .5);
            }

            float3 Quantize(float3 color, float steps, float noise, float mixAmount)
            {
                float3 continuous = color + noise * min(.065, rcp(steps));
                float3 quantized = floor(saturate(color) * steps + .5 + noise) / steps;
                return saturate(lerp(continuous, quantized, mixAmount));
            }

            float Printed(float2 px, float3 color, float grain, float steps)
            {
                float s, c;
                sincos(_AYSRaster.x, s, c);
                float2x2 rotate = float2x2(c, -s, s, c);
                float2 grid = mul(rotate, px) / _AYSAlgorithm.z;
                float2 center = (floor(grid) + .5) * _AYSAlgorithm.z;
                float2 centerUV = saturate(mul(center, rotate) * _AYSImageSize.zw);
                float srcTone = Luma(color);
                if (SAMPLE_TEXTURE2D_X(_AYSProtectedPixels, sampler_PointClamp, centerUV).r < .5)
                    srcTone = Luma(Grade(Perceptual(SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, centerUV).rgb)));
                float tone = lerp(srcTone, round(srcTone * steps) / steps, _AYSLook.x);
                float radius = sqrt(saturate(1 - tone)) * .65 * _AYSRaster.y;
                float distance = length(frac(grid) - .5);
                float edge = max(.035, .46 / _AYSAlgorithm.z);
                float ink = _AYSRaster.z > .5 ? step(distance, radius) : 1 - smoothstep(radius - edge, radius + edge, distance);
                return ink * smoothstep(0, .07, radius) * grain;
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float4 original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv);
                if (SAMPLE_TEXTURE2D_X(_AYSProtectedPixels, sampler_PointClamp, uv).r > .5) return original;

                float mode = _AYSAlgorithm.x;
                float2 px = floor(uv * _AYSImageSize.xy) + .5;
                if (_AYSScreen.x > .5)
                {
                    float2 grid = _AYSScreen.yz;
                    float2 cell = (floor(uv * grid) + .5) / grid;
                    if (SAMPLE_TEXTURE2D_X(_AYSProtectedPixels, sampler_PointClamp, cell).r < .5)
                    {
                        original = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, cell);
                        px = floor(cell * _AYSImageSize.xy) + .5;
                    }
                }
                if (mode < .5) return original;

                float3 originalColor = Perceptual(max(0, original.rgb));
                float3 preservedHeadroom = max(0, originalColor - 1);
                float3 color = Grade(saturate(originalColor));
                float intensity = _AYSAlgorithm.y;
                float size = _AYSAlgorithm.z;
                float steps = _AYSAlgorithm.w;
                uint2 pattern = (uint2)floor(px / size);
                if (mode < 1.5)
                    color = Quantize(color, steps, Bayer(pattern, (uint)_AYSScreen.w) * intensity, _AYSLook.x);
                else if (mode < 2.5)
                    color = Quantize(color, steps, Blue(pattern) * intensity, _AYSLook.x);
                else if (mode < 3.5)
                {
                    float noise = (_AYSRaster.w > .5 ? Blue(pattern) : Bayer(pattern, (uint)_AYSScreen.w)) * intensity;
                    float tone = Luma(color);
                    if (_AYSLengths.w > .5)
                        color = lerp(_AYSDark.rgb, _AYSLight.rgb, step(.5, tone + noise));
                    else
                    {
                        float band = Quantize(tone.xxx, steps, noise, _AYSLook.x).x;
                        float3 preserved = saturate(color + band - tone);
                        color = lerp(preserved, lerp(_AYSDark.rgb, _AYSLight.rgb, band), _AYSLook.w);
                    }
                }
                else if (mode < 4.5)
                {
                    color = Quantize(color, steps, 0, _AYSLook.x);
                    color *= 1 - Printed(px, color, intensity, steps);
                }
                else
                {
                    float lum = Luma(color);
                    float shadowToMid = smoothstep(_AYSLengths.x-_AYSLengths.z, _AYSLengths.x+_AYSLengths.z, lum);
                    float midToLight = smoothstep(_AYSLengths.y-_AYSLengths.z, _AYSLengths.y+_AYSLengths.z, lum);
                    float influence = lerp(lerp(_AYSWeights.x, _AYSWeights.y, shadowToMid), _AYSWeights.z, midToLight);
                    color = Quantize(color, steps, Blue(pattern)*intensity*influence, _AYSLook.x*influence);
                }
                return float4(Linear(color + preservedHeadroom), original.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Protect visible content"
            ZTest Always ZWrite Off Cull Back ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex MaskVertex
            #pragma fragment MaskFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Attributes { float3 positionOS : POSITION; };
            struct MaskVaryings { float4 positionCS : SV_POSITION; };
            MaskVaryings MaskVertex(Attributes input)
            {
                MaskVaryings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                return output;
            }

            half MaskFragment(MaskVaryings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float deviceDepth = LinearEyeDepth(input.positionCS.z, _ZBufferParams);
                clip(sceneDepth + max(.0025, deviceDepth * .001) - deviceDepth);
                return 1;
            }
            ENDHLSL
        }
    }
}
