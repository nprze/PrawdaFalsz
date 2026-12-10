using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    // The weather-map archive of a news site: one temperature map for every month in a range of years, generated at runtime.
    // Temperatures come from a simple climate (a typical value for each month, a per-segment offset, a slow trend and a
    // fixed pseudo-random spread), unless a month has its own temperatures. The colour scale changes now and then: every
    // era starts in a given month and uses its own scale, so the same temperatures look calmer or more alarming depending
    // on when the map was published.
    [CreateAssetMenu(fileName = "ArchiwumMap", menuName = "ARE YOU SURE/Archiwum map")]
    public sealed class AYSMapArchive : ScriptableObject
    {
        [Serializable]
        public sealed class Era
        {
            [Tooltip("Rok, od którego obowiązuje ta skala.")]
            public int year;
            [Tooltip("Miesiąc (1-12), od którego obowiązuje ta skala.")]
            [Range(1, 12)] public int month = 1;
            public AYSTemperatureScale scale;
        }

        [Serializable]
        public sealed class MonthOverride
        {
            public int year;
            [Range(1, 12)] public int month = 1;
            [Tooltip("Temperatury segmentów w kolejności segmentów mapy wzorcowej.")]
            public int[] temperatures = Array.Empty<int>();
        }

        [Header("Mapa")]
        [Tooltip("Mapa, z której archiwum bierze tło, segmenty i położenie napisów (jej temperatury i skala nie są używane).")]
        public AYSTemperatureMap template;

        [Header("Zakres archiwum")]
        public int firstYear = 2000;
        [Range(1, 12)] public int firstMonth = 1;
        public int lastYear = 2026;
        [Range(1, 12)] public int lastMonth = 11;

        [Header("Skale w kolejnych okresach")]
        [Tooltip("Okresy w kolejności dat; każdy obowiązuje od podanego miesiąca do początku następnego.")]
        public Era[] eras = Array.Empty<Era>();

        [Header("Klimat")]
        [Tooltip("Typowa temperatura w każdym miesiącu, od stycznia do grudnia.")]
        public float[] monthlyMeans = { -2, -1, 3, 9, 14, 17, 19, 19, 14, 9, 4, 0 };
        [Tooltip("Ile każdy segment jest cieplejszy (+) lub chłodniejszy (-) od typowej temperatury, w kolejności segmentów.")]
        public float[] segmentOffsets = Array.Empty<float>();
        [Tooltip("Ocieplenie na rok, w stopniach.")]
        public float trendPerYear = .03f;
        [Tooltip("Największe losowe odchylenie od typowej temperatury, w stopniach (stałe dla danego miesiąca).")]
        public int spread = 3;

        [Header("Co pokazują liczby")]
        [Tooltip("Miesiące ciepłe (od-do): mapa pokazuje najwyższą temperaturę miesiąca; w pozostałych najniższą.")]
        [Range(1, 12)] public int warmFrom = 4;
        [Range(1, 12)] public int warmTo = 9;
        public string warmCaption = "Najwyższa temperatura w miesiącu";
        public string coldCaption = "Najniższa temperatura w miesiącu";
        public bool IsWarm(int month) => month >= warmFrom && month <= warmTo;
        public int seed = 2005;

        [Header("Wyjątki")]
        [Tooltip("Miesiące z ręcznie podanymi temperaturami.")]
        public MonthOverride[] overrides = Array.Empty<MonthOverride>();

        // Generated maps of the months looked at recently; older ones are released to keep memory low.
        const int CachedMonths = 6;
        [NonSerialized] readonly Dictionary<int, AYSTemperatureMap> cache = new();
        [NonSerialized] readonly List<int> recent = new();

        static int Key(int year, int month) => year * 12 + month - 1;

        public bool Has(int year, int month) =>
            template && month >= 1 && month <= 12 && Key(year, month) >= Key(firstYear, firstMonth) && Key(year, month) <= Key(lastYear, lastMonth);

        public AYSTemperatureScale ScaleFor(int year, int month)
        {
            AYSTemperatureScale found = null;
            int best = int.MinValue, key = Key(year, month);
            foreach (var era in eras)
            {
                if (era == null) continue;
                int start = Key(era.year, era.month);
                if (start <= key && start > best) { best = start; found = era.scale; }
            }
            return found;
        }

        public int[] TemperaturesFor(int year, int month)
        {
            int count = template ? template.segments.Length : 0;
            foreach (var entry in overrides)
                if (entry != null && entry.year == year && entry.month == month && entry.temperatures.Length >= count)
                    return entry.temperatures;

            var result = new int[count];
            float mean = monthlyMeans != null && monthlyMeans.Length == 12 ? monthlyMeans[month - 1] : 10;
            for (int s = 0; s < count; s++)
            {
                float offset = segmentOffsets != null && s < segmentOffsets.Length ? segmentOffsets[s] : 0;
                // The whole map shares most of the month's deviation; each segment adds a little of its own.
                float shared = Noise(year, month, -1) * spread;
                float own = Noise(year, month, s) * Mathf.Min(1, spread);
                result[s] = Mathf.RoundToInt(mean + offset + trendPerYear * (year - firstYear) + shared + own);
            }
            return result;
        }

        // A map of the given month, or null outside the archive.
        public AYSTemperatureMap MapFor(int year, int month)
        {
            if (stale) { Clear(); stale = false; }
            if (!Has(year, month)) return null;
            int key = Key(year, month);
            recent.Remove(key);
            recent.Add(key);
            if (cache.TryGetValue(key, out var map) && map) return map;

            map = CreateInstance<AYSTemperatureMap>();
            map.name = $"{name} {year}-{month:00}";
            map.hideFlags = HideFlags.DontSave;
            map.background = template.background;
            map.scale = ScaleFor(year, month);
            map.caption = IsWarm(month) ? warmCaption : coldCaption;
            var temperatures = TemperaturesFor(year, month);
            map.segments = new AYSTemperatureMap.Segment[template.segments.Length];
            for (int s = 0; s < map.segments.Length; s++)
            {
                var source = template.segments[s];
                map.segments[s] = source == null ? null : new AYSTemperatureMap.Segment
                {
                    name = source.name, layer = source.layer, labelOffset = source.labelOffset, temperature = temperatures[s]
                };
            }
            cache[key] = map;

            while (recent.Count > CachedMonths)
            {
                int oldest = recent[0];
                recent.RemoveAt(0);
                if (cache.TryGetValue(oldest, out var old)) { cache.Remove(oldest); Discard(old); }
            }
            return map;
        }

        // Fixed pseudo-random value in -1..1 for a month and a segment (-1 = the whole map).
        float Noise(int year, int month, int segment)
        {
            unchecked
            {
                uint h = (uint)(seed * 73856093) ^ (uint)(year * 19349663) ^ (uint)(month * 83492791) ^ (uint)((segment + 2) * 2654435761u);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 32767.5f - 1;
            }
        }

        // Edits in the inspector only mark the cache; it is cleared the next time a map is asked for.
        [NonSerialized] bool stale;
        void OnValidate() => stale = true;
        void OnDisable() => Clear();

        void Clear()
        {
            foreach (var map in cache.Values) Discard(map);
            cache.Clear();
            recent.Clear();
        }

        static void Discard(AYSTemperatureMap map)
        {
            if (!map) return;
            if (Application.isPlaying) Destroy(map);
            else DestroyImmediate(map);
        }
    }
}
