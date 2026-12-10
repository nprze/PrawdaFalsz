using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace AreYouSure.ApartmentRework
{
    // Low-frequency diffuse return from the ceiling and walls of this room.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class ApartmentRoomBounce : MonoBehaviour
    {
        [Serializable] public struct Emitter
        {
            public Light lamp;
            public float returnPerUnit;
        }

        [Serializable] public struct Surface
        {
            public MeshRenderer renderer;
            public int materialSlot;
            public Vector3 samplePoint;
        }

        [SerializeField] Emitter[] sources;
        [SerializeField] Surface[] surfaces;
        Color[] radiance;
        Vector3[] sourcePositions;
        MaterialPropertyBlock block;
        readonly SphericalHarmonicsL2[] probe = new SphericalHarmonicsL2[1];
        bool stale = true;

        public void Configure(Emitter[] lamps, Surface[] receivers)
        {
            sources = lamps;
            surfaces = receivers;
            stale = true;
            Refresh();
        }

        void OnEnable()
        {
            stale = true;
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            Refresh();
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            if (surfaces == null) return;
            probe[0] = default;
            foreach (var surface in surfaces) Write(surface);
        }

        void BeforeCamera(ScriptableRenderContext context, Camera camera) => Refresh();

        void Refresh()
        {
            if (sources == null || surfaces == null) return;
            if (radiance == null || radiance.Length != sources.Length)
            {
                radiance = new Color[sources.Length];
                sourcePositions = new Vector3[sources.Length];
                stale = true;
            }
            for (int i = 0; i < sources.Length; i++)
            {
                var lamp = sources[i].lamp;
                Color light = Color.black;
                Vector3 position = lamp ? lamp.transform.position : Vector3.zero;
                if (lamp && lamp.isActiveAndEnabled && lamp.intensity > 0)
                {
                    Color tint = lamp.color.linear;
                    if (lamp.useColorTemperature) tint *= Mathf.CorrelatedColorTemperatureToRGB(lamp.colorTemperature);
                    light = tint * (lamp.intensity * sources[i].returnPerUnit);
                }
                stale |= radiance[i] != light || sourcePositions[i] != position;
                radiance[i] = light;
                sourcePositions[i] = position;
            }
            if (!stale) return;
            stale = false;
            foreach (var surface in surfaces)
            {
                var harmonics = new SphericalHarmonicsL2();
                for (int i = 0; i < radiance.Length; i++)
                {
                    if (radiance[i].maxColorComponent <= 0) continue;
                    Vector3 towardsLamp = sourcePositions[i] - surface.samplePoint;
                    float falloff = .58f + .62f / (1 + .14f * towardsLamp.sqrMagnitude);
                    Color reflected = radiance[i] * falloff;
                    harmonics.AddAmbientLight(reflected * .84f);
                    harmonics.AddDirectionalLight(Vector3.up, reflected, .24f);
                    Vector3 towardsWall = new Vector3(towardsLamp.x, .6f, towardsLamp.z).normalized;
                    harmonics.AddDirectionalLight(towardsWall, reflected, .14f);
                }
                probe[0] = harmonics;
                Write(surface);
            }
        }

        void Write(Surface surface)
        {
            var receiver = surface.renderer;
            if (!receiver) return;
            block ??= new MaterialPropertyBlock();
            block.Clear();
            int slot = surface.materialSlot;
            if (slot < 0) receiver.GetPropertyBlock(block);
            else receiver.GetPropertyBlock(block, slot);
            block.CopySHCoefficientArraysFrom(probe);
            if (slot < 0) receiver.SetPropertyBlock(block);
            else receiver.SetPropertyBlock(block, slot);
        }
    }
}
