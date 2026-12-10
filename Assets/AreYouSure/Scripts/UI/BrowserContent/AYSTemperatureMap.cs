using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    // A temperature map built at runtime: every segment of the map is recoloured with the colour its temperature
    // has in the map's scale (a separate AYSTemperatureScale asset, which many maps can share).
    // Segment textures are full-size layers (same size as the background) drawn in their place;
    // their black outline is kept, only the fill colour is replaced.
    // The textures must be imported with Read/Write enabled, no power-of-two scaling and no compression.
    [CreateAssetMenu(fileName = "MapaTemperatur", menuName = "ARE YOU SURE/Mapa temperatur")]
    public sealed class AYSTemperatureMap : ScriptableObject
    {
        [Serializable]
        public sealed class Segment
        {
            [Tooltip("Nazwa tylko dla porządku w inspektorze.")]
            public string name;
            [Tooltip("Warstwa segmentu: obraz tej samej wielkości co tło, z segmentem w jego miejscu i przezroczystą resztą.")]
            public Texture2D layer;
            public int temperature;
            [Tooltip("Przesunięcie napisu względem środka segmentu, w pikselach obrazu (x w prawo, y w dół).")]
            public Vector2 labelOffset;
        }

        [Header("Obrazy")]
        [Tooltip("Tło mapy (morze, sąsiednie lądy). Wyznacza rozmiar mapy.")]
        public Texture2D background;
        public Segment[] segments = Array.Empty<Segment>();

        [Header("Skala temperatur")]
        [Tooltip("Skala kolorów (osobny asset: Create → ARE YOU SURE → Skala temperatur). Bez skali segmenty są szare.")]
        public AYSTemperatureScale scale;

        [Tooltip("Co pokazują liczby na mapie, np. „Temperatura minimalna”. Wyświetlane pod tytułem strony.")]
        public string caption;

        [NonSerialized] Texture2D built;
        [NonSerialized] AYSTemperatureScale builtScale;
        [NonSerialized] int builtScaleVersion;
        [NonSerialized] Vector2[] labelPoints;
        // Set when the asset is edited, so the map is rebuilt the next time it is drawn (e.g. while tweaking it in Play mode).
        [NonSerialized] bool stale;
        // A failed build (missing or unreadable texture) is not retried every frame, only after the asset changes.
        [NonSerialized] bool attempted;

        public Color ColorFor(int temperature) => scale ? scale.ColorFor(temperature) : new Color(.62f, .62f, .62f);

        // Rebuild when this map or its scale was edited, or a different scale was plugged in.
        bool NeedsBuild => stale || !built && !attempted || builtScale != scale || scale && builtScaleVersion != scale.version;

        // The recoloured map; built on first use and kept until the asset changes.
        public Texture2D Texture
        {
            get
            {
                if (NeedsBuild) Build();
                return built;
            }
        }

        // Where the temperature label of a segment goes, in 0..1 of the map (y from the top).
        public Vector2 LabelPoint(int segment)
        {
            if (NeedsBuild) Build();
            return labelPoints != null && segment >= 0 && segment < labelPoints.Length ? labelPoints[segment] : new Vector2(.5f, .5f);
        }

        void OnValidate() => stale = true;
        void OnDisable()
        {
            Release();
            attempted = false;
        }

        void Release()
        {
            if (built)
            {
                if (Application.isPlaying) Destroy(built);
                else DestroyImmediate(built);
            }
            built = null;
            labelPoints = null;
        }

        void Build()
        {
            stale = false;
            attempted = true;
            builtScale = scale;
            builtScaleVersion = scale ? scale.version : 0;
            Release();
            if (!background) return;
            int width = background.width, height = background.height;
            var pixels = ReadPixels(background);
            if (pixels == null) return;
            labelPoints = new Vector2[segments.Length];

            for (int s = 0; s < segments.Length; s++)
            {
                var segment = segments[s];
                labelPoints[s] = new Vector2(.5f, .5f);
                if (segment == null || !segment.layer) continue;
                if (segment.layer.width != width || segment.layer.height != height)
                {
                    Debug.LogWarning($"{name}: warstwa {segment.layer.name} ma inny rozmiar niż tło ({width}x{height}).", this);
                    continue;
                }
                var layer = ReadPixels(segment.layer);
                if (layer == null) continue;
                var centre = Paint(pixels, layer, width, height, ColorFor(segment.temperature));
                // Texture rows go from the bottom; labels are placed from the top.
                labelPoints[s] = new Vector2((centre.x + segment.labelOffset.x) / width,
                    1 - (centre.y - segment.labelOffset.y) / height);
            }

            built = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name + " (zbudowana)", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp
            };
            built.SetPixels32(pixels);
            built.Apply(false, true);
        }

        Color32[] ReadPixels(Texture2D texture)
        {
            if (texture.isReadable) return texture.GetPixels32();
            Debug.LogWarning($"{name}: tekstura {texture.name} musi mieć włączone Read/Write w ustawieniach importu.", this);
            return null;
        }

        // Paints one segment layer over the map in the new colour and returns the segment's centre (texture pixels).
        // The segment's own fill colour is the most common opaque colour of the layer; every pixel keeps how much darker
        // than that fill it is (the outline and its anti-aliasing), so only the fill changes colour.
        static Vector2 Paint(Color32[] map, Color32[] layer, int width, int height, Color target)
        {
            var counts = new Dictionary<int, int>();
            double sumX = 0, sumY = 0, weight = 0;
            for (int i = 0; i < layer.Length; i++)
            {
                var p = layer[i];
                if (p.a == 0) continue;
                double w = p.a / 255.0;
                sumX += i % width * w;
                sumY += i / width * w;
                weight += w;
                if (p.a < 255) continue;
                int key = p.r >> 2 << 12 | p.g >> 2 << 6 | p.b >> 2;
                counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            if (weight <= 0) return new Vector2(width * .5f, height * .5f);

            int fillKey = 0, best = -1;
            foreach (var pair in counts)
                if (pair.Value > best) { best = pair.Value; fillKey = pair.Key; }
            var fill = new Color((fillKey >> 12 & 63) / 63f, (fillKey >> 6 & 63) / 63f, (fillKey & 63) / 63f);
            float fillLuminance = Mathf.Max(.02f, Luminance(fill));

            for (int i = 0; i < layer.Length; i++)
            {
                var p = layer[i];
                if (p.a == 0) continue;
                Color source = p;
                float ink = Mathf.Clamp01(1 - Luminance(source) / fillLuminance);
                var colour = Color.Lerp(target, Color.black, ink);
                Color under = map[i];
                float a = source.a;
                map[i] = new Color(
                    Mathf.Lerp(under.r, colour.r, a), Mathf.Lerp(under.g, colour.g, a), Mathf.Lerp(under.b, colour.b, a),
                    Mathf.Max(under.a, a));
            }
            return new Vector2((float)(sumX / weight), (float)(sumY / weight));
        }

        static float Luminance(Color c) => c.r * .299f + c.g * .587f + c.b * .114f;
    }
}
