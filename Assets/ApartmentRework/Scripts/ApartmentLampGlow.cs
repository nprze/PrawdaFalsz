using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure.ApartmentRework
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Light))]
    public sealed class ApartmentLampGlow : MonoBehaviour
    {
        [SerializeField] Renderer fixture;
        [SerializeField] int bulbSlot;
        [SerializeField] float bulbGain;
        [SerializeField] int shadeSlot = -1;
        [SerializeField] float shadeGain;
        [SerializeField] Renderer frontGlass;
        [SerializeField] Light bounce;
        [SerializeField] float bounceRatio;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int Radiance = Shader.PropertyToID("_LampRadiance");
        Light source;
        MaterialPropertyBlock block;
        Color lastColor;
        bool current;

        public void Configure(Renderer target, int bulb, float gain, int shade, float shadeResponse, Light reflectedLight, float reflectedFraction)
        {
            fixture = target;
            bulbSlot = bulb;
            bulbGain = gain;
            shadeSlot = shade;
            shadeGain = shadeResponse;
            bounce = reflectedLight;
            bounceRatio = reflectedFraction;
            current = false;
            Sync();
        }

        void OnEnable()
        {
            source = GetComponent<Light>();
            current = false;
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            Sync();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            if (fixture) Apply(Color.black);
            if (bounce) bounce.enabled = false;
            current = false;
        }

        void BeforeCamera(ScriptableRenderContext context, Camera camera) => Sync();
        void LateUpdate() => Sync();

        void Sync()
        {
            if (!fixture || !source) return;
            if (bounce)
            {
                bool lit = source.isActiveAndEnabled && source.intensity > 0;
                if (bounce.enabled != lit) bounce.enabled = lit;
                float level = source.intensity * bounceRatio;
                if (!Mathf.Approximately(bounce.intensity, level)) bounce.intensity = level;
                if (bounce.color != source.color) bounce.color = source.color;
                if (bounce.useColorTemperature != source.useColorTemperature) bounce.useColorTemperature = source.useColorTemperature;
                if (!Mathf.Approximately(bounce.colorTemperature, source.colorTemperature)) bounce.colorTemperature = source.colorTemperature;
            }
            Color tint = source.color.linear;
            if (source.useColorTemperature)
                tint *= Mathf.CorrelatedColorTemperatureToRGB(source.colorTemperature);
            Color value = source.isActiveAndEnabled ? tint * source.intensity : Color.black;
            value.a = 1;
            if (current && value == lastColor) return;
            Apply(value);
            lastColor = value;
            current = true;
        }

        void Apply(Color value)
        {
            block ??= new MaterialPropertyBlock();
            SetSlot(fixture, bulbSlot, value * bulbGain);
            if (shadeSlot >= 0) SetSlot(fixture, shadeSlot, value * shadeGain);
            if (frontGlass) SetSlot(frontGlass, 0, value * bulbGain);
        }

        void SetSlot(Renderer target, int slot, Color value)
        {
            block.Clear();
            target.GetPropertyBlock(block, slot);
            block.SetColor(Emission, value);
            block.SetVector(Radiance, (Vector4)value);
            target.SetPropertyBlock(block, slot);
        }
    }
}

