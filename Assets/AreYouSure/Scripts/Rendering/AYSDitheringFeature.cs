using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace AreYouSure
{
    public sealed class AYSDitheringFeature : ScriptableRendererFeature
    {
        public const uint ReadableLayer=1u<<6;
        public Shader shader;
        public Texture2D blueNoise;
        Material material;
        DitheringPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material=shader?CoreUtils.CreateEngineMaterial(shader):null;
            pass=new DitheringPass(material,blueNoise);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData renderingData)
        {
            var camera=renderingData.cameraData;
            if(!Application.isPlaying || camera.cameraType!=CameraType.Game || camera.renderType!=CameraRenderType.Base ||
                !material || !blueNoise || !AYSGraphics.Renders(camera.cameraTargetDescriptor.height))return;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class DitheringPass : ScriptableRenderPass
        {
            static readonly List<ShaderTagId> OpaquePasses=new()
            {
                new("UniversalForward"),new("UniversalForwardOnly"),new("SRPDefaultUnlit"),new("UniversalGBuffer")
            };
            static readonly int SourceId=Shader.PropertyToID("_BlitTexture"), ScaleId=Shader.PropertyToID("_BlitScaleBias");
            static readonly int MaskId=Shader.PropertyToID("_AYSProtectedPixels"), NoiseId=Shader.PropertyToID("_AYSNoise");
            static readonly int ImageId=Shader.PropertyToID("_AYSImageSize"), AlgorithmId=Shader.PropertyToID("_AYSAlgorithm");
            static readonly int LookId=Shader.PropertyToID("_AYSLook"), ScreenId=Shader.PropertyToID("_AYSScreen");
            static readonly int RasterId=Shader.PropertyToID("_AYSRaster"), DarkId=Shader.PropertyToID("_AYSDark");
            static readonly int LightId=Shader.PropertyToID("_AYSLight"), LengthsId=Shader.PropertyToID("_AYSLengths");
            static readonly int WeightsId=Shader.PropertyToID("_AYSWeights");
            readonly Material material;
            readonly Texture2D noise;
            readonly MaterialPropertyBlock properties=new();

            sealed class MaskData { public RendererListHandle objects; }
            sealed class FilterData
            {
                public TextureHandle source,mask;
                public Material material;
                public Texture2D noise;
                public MaterialPropertyBlock properties;
                public Vector4 image,algorithm,look,screen,raster,lengths,weights;
                public Color dark,light;
            }

            public DitheringPass(Material material,Texture2D noise)
            {
                this.material=material;
                this.noise=noise;
                renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture=true;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame)
            {
                var resources=frame.Get<UniversalResourceData>();
                if(resources.isActiveTargetBackBuffer || !resources.cameraDepthTexture.IsValid())return;
                var camera=frame.Get<UniversalCameraData>();
                var rendering=frame.Get<UniversalRenderingData>();
                var lights=frame.Get<UniversalLightData>();
                var source=resources.activeColorTexture;
                var desc=graph.GetTextureDesc(source);
                var maskDesc=desc;
                maskDesc.name="AYS screen protection";
                maskDesc.colorFormat=GraphicsFormat.R8_UNorm;
                maskDesc.msaaSamples=MSAASamples.None;
                maskDesc.clearBuffer=true;
                maskDesc.clearColor=Color.black;
                var mask=graph.CreateTexture(maskDesc);
                var drawing=RenderingUtils.CreateDrawingSettings(OpaquePasses,rendering,camera,lights,camera.defaultOpaqueSortFlags);
                drawing.overrideMaterial=material;
                drawing.overrideMaterialPassIndex=1;
                var filtering=new FilteringSettings(RenderQueueRange.opaque,-1,ReadableLayer);
                var objects=graph.CreateRendererList(new RendererListParams(rendering.cullResults,drawing,filtering));

                using(var builder=graph.AddRasterRenderPass<MaskData>("AYS · ochrona treści",out var data))
                {
                    data.objects=objects;
                    builder.UseRendererList(objects);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.SetRenderAttachment(mask,0,AccessFlags.Write);
                    // Clearing the mask is also required when all protected surfaces are off screen.
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (MaskData d,RasterGraphContext ctx)=>ctx.cmd.DrawRendererList(d.objects));
                }

                desc.name="AYS styled world";
                desc.msaaSamples=MSAASamples.None;
                desc.clearBuffer=false;
                var output=graph.CreateTexture(desc);
                using(var builder=graph.AddRasterRenderPass<FilterData>("AYS · styl obrazu",out var data))
                {
                    data.source=source;
                    data.mask=mask;
                    data.material=material;
                    data.noise=noise;
                    data.properties=properties;
                    SetProfile(data,camera,desc);
                    builder.UseTexture(source);
                    builder.UseTexture(mask);
                    builder.SetRenderAttachment(output,0,AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (FilterData d,RasterGraphContext ctx)=>Draw(d,ctx));
                }
                resources.cameraColor=output;
            }

            static void SetProfile(FilterData data,UniversalCameraData camera,TextureDesc desc)
            {
                var filter=AYSGraphics.Filter;
                var profile=AYSGraphics.Profile(filter);
                int width=desc.width>0?desc.width:camera.cameraTargetDescriptor.width;
                int height=desc.height>0?desc.height:camera.cameraTargetDescriptor.height;
                int virtualHeight=AYSGraphics.VirtualHeight;
                bool pixelate=AYSGraphics.Pixelation && virtualHeight>0 && virtualHeight<height;
                int virtualWidth=Mathf.Max(1,Mathf.RoundToInt((float)width/height*virtualHeight));
                data.image=new(width,height,1f/width,1f/height);
                data.algorithm=new((int)filter,profile.intensity,profile.pattern,profile.levels-1);
                data.look=new(profile.quantization,profile.saturation,profile.contrast,profile.monochrome);
                data.screen=new(pixelate?1:0,virtualWidth,virtualHeight,profile.bayer);
                data.raster=new(profile.dotAngle*Mathf.Deg2Rad,profile.dotSize,profile.sharpDots?1:0,profile.organicPattern?1:0);
                data.dark=profile.dark;
                data.light=profile.light;
                data.lengths=new(profile.shadowEnd,profile.midEnd,profile.transition,profile.twoTone?1:0);
                data.weights=new(profile.shadowWeight,profile.midWeight,profile.lightWeight,0);
            }

            static void Draw(FilterData data,RasterGraphContext context)
            {
                var block=data.properties;
                block.Clear();
                block.SetTexture(SourceId,data.source);
                block.SetTexture(MaskId,data.mask);
                block.SetTexture(NoiseId,data.noise);
                block.SetVector(ScaleId,new(1,1,0,0));
                block.SetVector(ImageId,data.image);
                block.SetVector(AlgorithmId,data.algorithm);
                block.SetVector(LookId,data.look);
                block.SetVector(ScreenId,data.screen);
                block.SetVector(RasterId,data.raster);
                block.SetVector(DarkId,data.dark);
                block.SetVector(LightId,data.light);
                block.SetVector(LengthsId,data.lengths);
                block.SetVector(WeightsId,data.weights);
                context.cmd.DrawProcedural(Matrix4x4.identity,data.material,0,MeshTopology.Triangles,3,1,block);
            }
        }
    }
}
