using System;
using UnityEngine;

namespace AreYouSure
{
    internal static class AYSAccessibility
    {
        internal struct Options
        {
            public float textScale, markers, interfaceVolume;
            public bool highContrast, hints, reduceMotion;
        }

        internal static Options Defaults => new()
        {
            textScale = 1f,
            markers = .8f,
            interfaceVolume = .72f,
            hints = true
        };

        internal const float LargeText = 1.15f, MaxTextScale = 1.35f;
        const string Prefix = "AYS07.";
        static Options? saved;
        internal static event Action Changed;
        internal static Options Current => saved ??= new Options
        {
            textScale = TextPreset(PlayerPrefs.GetFloat(Prefix+"text", 1f)),
            highContrast = PlayerPrefs.GetFloat(Prefix+"uiContrast") >= .5f,
            markers = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"markers", Defaults.markers)),
            interfaceVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"volume", Defaults.interfaceVolume)),
            hints = PlayerPrefs.GetInt(Prefix+"hints", 1) != 0,
            reduceMotion = PlayerPrefs.GetInt(Prefix+"reduceMotion") != 0
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            saved = null;
            Changed = null;
        }

        internal static void Apply(Options next)
        {
            if (next.Equals(Current)) return;
            saved = next;
            PlayerPrefs.SetFloat(Prefix+"text", next.textScale);
            PlayerPrefs.SetFloat(Prefix+"uiContrast", next.highContrast ? 1f : 0f);
            PlayerPrefs.SetInt(Prefix+"reduceMotion", next.reduceMotion ? 1 : 0);
            Changed?.Invoke();
        }

        static float TextPreset(float scale) =>
            scale >= (LargeText+MaxTextScale)*.5f ? MaxTextScale : scale >= (1+LargeText)*.5f ? LargeText : 1f;

        internal static int FontSize(int points) => Mathf.RoundToInt(points * Current.textScale);
        internal static float MotionWave(float phase) => Current.reduceMotion ? 0f : Mathf.Sin(phase);

        internal static Color ContrastColor(Color color, bool text = false)
        {
            if (!Current.highContrast) return color;
            Color target = color.grayscale < .5f ? Color.black : Color.white;
            target.a = color.a;
            return text ? target : Color.Lerp(color, target, .75f);
        }
    }
}
