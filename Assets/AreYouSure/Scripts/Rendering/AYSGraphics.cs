using System;
using UnityEngine;

namespace AreYouSure
{
    public enum AYSFilter { Off, Classic, Organic, TwoTone, Halftone, Shadows }

    [Serializable]
    public sealed class AYSFilterProfile
    {
        public float intensity, quantization, monochrome;
        public int pattern, levels;
        public float saturation = 1, contrast = 1;
        public int bayer = 4;
        public bool organicPattern, twoTone, sharpDots;
        public Color dark = new(.13f, .09f, .055f), light = new(.98f, .89f, .72f);
        public float dotAngle = 45, dotSize = 1;
        public float shadowWeight = .95f, midWeight = .67f, lightWeight = .025f;
        public float shadowEnd = .34f, midEnd = .70f, transition = .13f;

        public static AYSFilterProfile Default(AYSFilter filter)
        {
            return filter switch
            {
                AYSFilter.Classic => new() { intensity=.55f, pattern=2, levels=16, quantization=1 },
                AYSFilter.Organic => new() { intensity=.35f, pattern=1, levels=24, quantization=.83f },
                AYSFilter.TwoTone => new() { intensity=.75f, pattern=2, levels=4, quantization=1, monochrome=.70f, contrast=1.1f, organicPattern=true },
                AYSFilter.Halftone => new() { intensity=.45f, pattern=3, levels=12, quantization=.25f, monochrome=.10f },
                _ => new() { intensity=.30f, pattern=1, levels=24, quantization=.18f }
            };
        }

        public void Clamp()
        {
            intensity=Mathf.Clamp01(intensity);
            quantization=Mathf.Clamp01(quantization);
            monochrome=Mathf.Clamp01(monochrome);
            pattern=Mathf.Clamp(pattern,1,8);
            levels=Mathf.Clamp(levels,2,64);
            saturation=Mathf.Clamp(saturation,0,1.5f);
            contrast=Mathf.Clamp(contrast,.5f,1.5f);
            bayer=bayer==2 || bayer==8 ? bayer : 4;
            dotAngle=Mathf.Clamp(dotAngle,0,90);
            dotSize=Mathf.Clamp(dotSize,.35f,1.4f);
            shadowWeight=Mathf.Clamp01(shadowWeight);
            midWeight=Mathf.Clamp01(midWeight);
            lightWeight=Mathf.Clamp01(lightWeight);
            shadowEnd=Mathf.Clamp(shadowEnd,.03f,.57f);
            midEnd=Mathf.Clamp(midEnd,shadowEnd+.05f,.98f);
            transition=Mathf.Clamp(transition,.02f,.30f);
        }
    }

    public static class AYSGraphics
    {
        [Serializable]
        sealed class Settings
        {
            public AYSFilter filter;
            public bool pixelation;
            public int virtualHeight=540;
            public AYSFilterProfile[] profiles = NewProfiles();
        }

        const string PrefsKey="AYS.graphics.v06";
        public static readonly int[] VirtualHeights={360,480,540,720,900,1080,0};
        public static readonly string[] Names={"Wyłączony","Classic Retro","Organic Dither","Obra Dinn Inspired","Printed Halftone","Analog Shadows"};
        static Settings settings;
        static bool dirty;
        public static bool Bypass { get; set; }
        static Settings Current => settings ??= Load();
        public static AYSFilter Filter { get => Current.filter; set { if(Current.filter==value)return; Current.filter=value; Changed(); } }
        public static bool Pixelation { get => Current.pixelation; set { if(Current.pixelation==value)return; Current.pixelation=value; Changed(); } }
        public static int VirtualHeight { get => Current.virtualHeight; set { if(Current.virtualHeight==value)return; Current.virtualHeight=value; Changed(); } }
        public static bool Renders(int height) => !Bypass && (Filter!=AYSFilter.Off || (Pixelation && VirtualHeight>0 && VirtualHeight<height));
        public static AYSFilterProfile Profile(AYSFilter filter) => Current.profiles[(int)filter];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() { settings=null; Bypass=false; dirty=false; }

        static AYSFilterProfile[] NewProfiles()
        {
            var profiles=new AYSFilterProfile[Names.Length];
            for(int i=0;i<profiles.Length;i++)profiles[i]=AYSFilterProfile.Default((AYSFilter)i);
            return profiles;
        }

        static Settings Load()
        {
            var defaults=new Settings();
            string json=PlayerPrefs.GetString(PrefsKey);
            if(string.IsNullOrEmpty(json))return defaults;
            try { JsonUtility.FromJsonOverwrite(json,defaults); }
            catch(ArgumentException) { return new Settings(); }
            if(!Enum.IsDefined(typeof(AYSFilter),defaults.filter))defaults.filter=AYSFilter.Off;
            if(!Array.Exists(VirtualHeights,x=>x==defaults.virtualHeight))defaults.virtualHeight=540;
            if(defaults.profiles==null || defaults.profiles.Length!=Names.Length)defaults.profiles=NewProfiles();
            for(int i=0;i<defaults.profiles.Length;i++)
            {
                defaults.profiles[i]??=AYSFilterProfile.Default((AYSFilter)i);
                defaults.profiles[i].Clamp();
            }
            return defaults;
        }

        public static void Changed() => dirty=true;
        public static void Save()
        {
            if(!dirty)return;
            PlayerPrefs.SetString(PrefsKey,JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
            dirty=false;
        }

        internal static void Reload()
        {
            settings=null;
            dirty=false;
            Bypass=false;
        }

        public static void ResetFilter()
        {
            Current.profiles[(int)Filter]=AYSFilterProfile.Default(Filter);
            Changed();
        }

        public static void ResetAll()
        {
            settings=new Settings();
            Bypass=false;
            Changed();
        }
    }
}
