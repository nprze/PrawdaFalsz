using System;
using UnityEngine;

namespace AreYouSure
{
    // A colour scale for temperature maps: whole-degree bands and their colours. One scale can be used by many maps,
    // so maps with different temperatures can share it, and the same temperatures can be shown in different scales.
    [CreateAssetMenu(fileName = "SkalaTemperatur", menuName = "ARE YOU SURE/Skala temperatur")]
    public sealed class AYSTemperatureScale : ScriptableObject
    {
        [Serializable]
        public sealed class Band
        {
            [Tooltip("Najniższa temperatura przedziału (włącznie).")]
            public int from;
            [Tooltip("Najwyższa temperatura przedziału (włącznie).")]
            public int to;
            public Color color = Color.white;
        }

        [Tooltip("Przedziały temperatur (całkowite stopnie, oba końce włącznie) i ich kolory.")]
        public Band[] bands = Array.Empty<Band>();
        [Tooltip("Kolor segmentu, którego temperatura nie mieści się w żadnym przedziale skali.")]
        public Color outOfScale = new(.62f, .62f, .62f);
        [Tooltip("Tytuł legendy pod mapą.")]
        public string legendTitle = "Temperatura";

        // Bumped whenever the scale is edited, so maps using it know to rebuild.
        [NonSerialized] public int version;

        public Color ColorFor(int temperature)
        {
            foreach (var band in bands)
                if (band != null && temperature >= Mathf.Min(band.from, band.to) && temperature <= Mathf.Max(band.from, band.to))
                    return band.color;
            return outOfScale;
        }

        public static string BandLabel(Band band) =>
            band.from == band.to ? $"{band.from}°C" : $"{Mathf.Min(band.from, band.to)}–{Mathf.Max(band.from, band.to)}°C";

        void OnValidate() => version++;
    }
}
