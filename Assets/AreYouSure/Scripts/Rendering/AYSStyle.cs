using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AreYouSure
{
    [ExecuteAlways]
    public sealed class AYSStyle : MonoBehaviour
    {
        public AYSStyleProfile[] profiles;
        public Volume volume;
        public int activeProfile = 1;
        public bool school;
        public bool preserveApartmentBaseline;
        public bool worldDither=true;
        [Range(0,1)] public float ditherIntensity=.68f;
        [Range(1,4)] public int ditherPixelSize=2;
        [Range(0,1)] public float ditherToneFocus=.87f;
        UniversalRenderPipelineAsset runtimePipeline;
        RenderPipelineAsset originalPipeline;
        bool restoreApartmentGrading;
        bool accessibilityGradingApplied;
        public FullScreenPassRendererFeature inkFeature;
        public static readonly string[] Names = { "Sketchbook", "B · Graphic Analog", "C · Cinematic Retro", "URP Lit" };

        void OnEnable()
        {
            if(Application.isPlaying)
            {
                AYSAccessibility.Changed += ApplyAccessibility;
                worldDither=AYSGraphics.Filter!=AYSFilter.Off;
                SetSchool(school);
                ApplyAccessibility();
            }
            else Apply(activeProfile);
        }
        void OnValidate() { if (isActiveAndEnabled) Apply(activeProfile); }

        public void Apply(int index)
        {
            if (profiles == null || profiles.Length == 0) return;
            activeProfile = Mathf.Clamp(index,0,3);
            var p = profiles[Mathf.Min(activeProfile, profiles.Length-1)];
            if (p == null) return;
            bool baseline = activeProfile == 3;
            var sketch=AYSSketchSettings.Current;
            bool custom=activeProfile==0;
            Shader.SetGlobalFloat("_AYSPaintSaturation",custom?sketch.saturation:1);
            Shader.SetGlobalFloat("_AYSInkWidth",custom?sketch.width:1.25f);
            Shader.SetGlobalFloat("_AYSStyle", baseline ? 0 : p.strength*(custom?sketch.paint:1));
            Shader.SetGlobalFloat("_AYSSoftness",p.softness);
            Shader.SetGlobalFloat("_AYSContrast",custom?sketch.contrast:p.contrast);
            Shader.SetGlobalFloat("_AYSAmbient",p.ambient);
            Shader.SetGlobalFloat("_AYSShadowStrength",p.shadowStrength);
            Shader.SetGlobalFloat("_AYSDither",0);
            Shader.SetGlobalFloat("_AYSDitherSize",ditherPixelSize);
            Shader.SetGlobalFloat("_AYSDitherTone",ditherToneFocus);
            Shader.SetGlobalFloat("_AYSEdge",baseline ? 0 : p.edge);
            Shader.SetGlobalFloat("_AYSEdgeWidth",p.edgeWidth);
            Shader.SetGlobalFloat("_AYSGrain",baseline ? 0 : custom?sketch.grain:p.grain);
            Shader.SetGlobalFloat("_AYSToneMode",baseline ? 0 : custom?sketch.tones:p.paletteReduction);
            float ink=custom?sketch.ink:p.ink;
            Shader.SetGlobalFloat("_AYSInk",baseline || school ? 0 : ink);
            if(inkFeature)inkFeature.SetActive(!school && !baseline && ink>.005f);
            Shader.SetGlobalColor("_AYSShadowTint",p.shadowTint);
            Shader.SetGlobalColor("_AYSMidTint",p.midTint);
            Shader.SetGlobalColor("_AYSHighlightTint",p.highlightTint);
            if (Application.isPlaying && volume && volume.profile && !(baseline && preserveApartmentBaseline))
            {
                restoreApartmentGrading=preserveApartmentBaseline;
                if (volume.profile.TryGet<FilmGrain>(out var grainFx))
                    grainFx.intensity.Override(0);
                if (volume.profile.TryGet<ColorAdjustments>(out var grading))
                    grading.saturation.Override(-7);
                if (volume.profile.TryGet<Bloom>(out var bloom))
                    bloom.intensity.Override(school ? .05f : .11f);
            }
            else if(Application.isPlaying && restoreApartmentGrading && volume && volume.sharedProfile)
            {
                if(volume.sharedProfile.TryGet<FilmGrain>(out var grain) && volume.profile.TryGet<FilmGrain>(out var appliedGrain))Restore(appliedGrain.intensity,grain.intensity);
                if(volume.sharedProfile.TryGet<ColorAdjustments>(out var color) && volume.profile.TryGet<ColorAdjustments>(out var appliedColor))Restore(appliedColor.saturation,color.saturation);
                if(volume.sharedProfile.TryGet<Bloom>(out var bloom) && volume.profile.TryGet<Bloom>(out var appliedBloom))Restore(appliedBloom.intensity,bloom.intensity);
                restoreApartmentGrading=false;
            }
            if (Application.isPlaying && runtimePipeline)
                runtimePipeline.renderScale = 1;
        }

        static void Restore(VolumeParameter<float> current,VolumeParameter<float> authored)
        {
            current.value=authored.value;
            current.overrideState=authored.overrideState;
        }

        void ApplyAccessibility()
        {
            if(!volume) return;
            bool adjusted=AYSAccessibility.Current.highContrast;
            if(!adjusted && !accessibilityGradingApplied) return;

            var profile=volume.profile;
            if(!profile.TryGet<ColorAdjustments>(out var grading))
                grading=profile.Add<ColorAdjustments>(false);
            ColorAdjustments authored=null;
            if(volume.sharedProfile) volume.sharedProfile.TryGet(out authored);
            ApplyOffset(grading.contrast,authored?.contrast,adjusted ? 20f : 0f);
            ApplyOffset(grading.postExposure,authored?.postExposure,adjusted ? .15f : 0f);
            accessibilityGradingApplied=adjusted;
        }

        static void ApplyOffset(VolumeParameter<float> parameter,VolumeParameter<float> authored,float offset)
        {
            parameter.value=(authored?.value ?? 0f)+offset;
            parameter.overrideState=offset!=0 || (authored?.overrideState ?? false);
        }

        public void SetDither(bool enabled)
        {
            worldDither=enabled;
            AYSGraphics.Filter=enabled?AYSFilter.Shadows:AYSFilter.Off;
            Apply(activeProfile);
        }

        public void SetSchool(bool value)
        {
            school = value;
            if (runtimePipeline == null && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset configured)
            {
                originalPipeline = QualitySettings.renderPipeline;
                runtimePipeline = Instantiate(configured);
                runtimePipeline.hideFlags = HideFlags.DontSave;
                QualitySettings.renderPipeline = runtimePipeline;
            }
            if (runtimePipeline)
            {
                if(!preserveApartmentBaseline || value){
                runtimePipeline.shadowDistance = value ? 14 : 27;
                runtimePipeline.shadowCascadeCount = value ? 1 : 2;
                runtimePipeline.msaaSampleCount = value ? 1 : 2;
                }else if(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset original){
                    runtimePipeline.shadowDistance=original.shadowDistance;
                    runtimePipeline.shadowCascadeCount=original.shadowCascadeCount;
                    runtimePipeline.msaaSampleCount=original.msaaSampleCount;
                }
            }
            Apply(activeProfile);
        }

        void OnDisable()
        {
            AYSAccessibility.Changed -= ApplyAccessibility;
            if (!runtimePipeline) return;
            if (QualitySettings.renderPipeline == runtimePipeline) QualitySettings.renderPipeline = originalPipeline;
            Destroy(runtimePipeline);
        }
    }
}
