using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    public sealed class AYSDisplaySettings : MonoBehaviour
    {
        [Serializable]
        public struct Display : IEquatable<Display>
        {
            public FullScreenMode mode;
            public int width, height;
            public Display(FullScreenMode mode,int width,int height) { this.mode=mode; this.width=width; this.height=height; }
            public bool Equals(Display other) => mode==other.mode && width==other.width && height==other.height;
        }

        [Serializable]
        sealed class Settings
        {
            public Display confirmed=Default;
            public int cap=-1;
            public bool vsync;
        }

        const string PrefsKey="AYS.display.v06";
        const float ConfirmSeconds=12;
        public static readonly int[] Caps={30,60,90,120,144,-1};
        public static readonly FullScreenMode[] Modes={FullScreenMode.Windowed,FullScreenMode.FullScreenWindow,FullScreenMode.ExclusiveFullScreen};
        static readonly Vector2Int[] WindowSizes={new(960,540),new(1280,720),new(1366,768),new(1600,900),new(1920,1080)};
        public static Display Default => new(FullScreenMode.Windowed,1600,900);
        public static AYSDisplaySettings Instance { get; private set; }
        public static Display Actual => new(Screen.fullScreenMode,Screen.width,Screen.height);
        Settings settings;
        Display previous, observed;
        double deadline, settleUntil, saveAfter, styleSaveAfter;
        bool ignoreOsSize;
        public bool Pending { get; private set; }
        public FullScreenMode RequestedMode { get; private set; }
        public bool UsingBorderlessFallback => Pending && RequestedMode==FullScreenMode.ExclusiveFullScreen &&
            Time.realtimeSinceStartupAsDouble>=settleUntil && Screen.fullScreenMode==FullScreenMode.FullScreenWindow;
        public int SecondsLeft => Pending ? Mathf.Max(0,Mathf.CeilToInt((float)(deadline-Time.realtimeSinceStartupAsDouble))) : 0;
        public int Cap { get=>settings.cap; set { if(settings.cap==value)return; settings.cap=value; ApplyFrameRate(); Save(); } }
        public bool VSync { get=>settings.vsync; set { if(settings.vsync==value)return; settings.vsync=value; ApplyFrameRate(); Save(); } }

        void Awake()
        {
            Instance=this;
            settings=new Settings();
            try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(PrefsKey,"{}"),settings); }
            catch(ArgumentException) { settings=new Settings(); }
            if(!Array.Exists(Caps,x=>x==settings.cap))settings.cap=-1;
            if(!Array.Exists(Modes,x=>x==settings.confirmed.mode) || settings.confirmed.width<320 || settings.confirmed.height<240)
                settings.confirmed=Default;
            ignoreOsSize=Application.isEditor || Environment.GetCommandLineArgs().Any(x=>x.StartsWith("-screen-",StringComparison.Ordinal) || x=="--ays-review");
            ApplyFrameRate();
            observed=Actual;
        }

        IEnumerator Start()
        {
            yield return null;
            if(!ignoreOsSize && PlayerPrefs.HasKey(PrefsKey))Apply(settings.confirmed);
        }

        void Update()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            if(now>=styleSaveAfter)
            {
                AYSGraphics.Save();
                styleSaveAfter=now+.40;
            }
            if(Pending)
            {
                if(now>=deadline)Revert();
                return;
            }
            if(ignoreOsSize || now<settleUntil)return;
            var actual=Actual;
            if(!actual.Equals(observed))
            {
                observed=actual;
                saveAfter=now+.8;
            }
            if(saveAfter>0 && now>=saveAfter && actual.width>=320 && actual.height>=240)
            {
                settings.confirmed=actual;
                saveAfter=0;
                Save();
            }
        }

        public void Trial(Display next)
        {
            if(Pending || Actual.Equals(next))return;
            previous=Actual;
            Pending=true;
            RequestedMode=next.mode;
            deadline=Time.realtimeSinceStartupAsDouble+ConfirmSeconds;
            saveAfter=0;
            Apply(next);
        }

        public void Confirm()
        {
            if(!Pending || Time.realtimeSinceStartupAsDouble<settleUntil-.35)return;
            Pending=false;
            settings.confirmed=observed=Actual;
            Save();
        }

        public void Revert()
        {
            if(!Pending)return;
            Pending=false;
            Apply(previous);
            observed=previous;
        }

        public void ResetFrameRate()
        {
            settings.cap=-1;
            settings.vsync=false;
            ApplyFrameRate();
            Save();
        }

        void Apply(Display value)
        {
            settleUntil=Time.realtimeSinceStartupAsDouble+.70;
            if(value.mode==FullScreenMode.FullScreenWindow)
            {
                var native=Screen.currentResolution;
                Screen.SetResolution(native.width,native.height,value.mode);
                return;
            }
            Screen.SetResolution(value.width,value.height,value.mode);
        }

        void ApplyFrameRate()
        {
            QualitySettings.vSyncCount=settings.vsync?1:0;
            Application.targetFrameRate=settings.cap;
        }

        public static Vector2Int[] Resolutions(FullScreenMode mode,Vector2Int selected)
        {
            var screen=Screen.currentResolution;
            Vector2Int native=new(screen.width,screen.height);
            if(mode==FullScreenMode.FullScreenWindow)return new[]{native};
            var sizes=new HashSet<Vector2Int>();
            foreach(var size in Screen.resolutions)
                if(size.width>=960 && size.height>=540)sizes.Add(new(size.width,size.height));
            if(mode==FullScreenMode.Windowed)
            {
                foreach(var limit in WindowSizes)
                    if(limit.x<=native.x && limit.y<=native.y)sizes.Add(limit);
                sizes.Add(selected);
            }
            if(sizes.Count==0)sizes.Add(native);
            return sizes.OrderBy(s=>s.x).ThenBy(s=>s.y).ToArray();
        }

        public static string ModeName(FullScreenMode mode) => mode switch
        {
            FullScreenMode.ExclusiveFullScreen=>"Pełny ekran",
            FullScreenMode.FullScreenWindow=>"Pełny ekran bez ramek",
            _=>"Okno"
        };

        void Save()
        {
            PlayerPrefs.SetString(PrefsKey,JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
        }

        void OnApplicationQuit() => AYSGraphics.Save();
        void OnDestroy() { if(Instance==this)Instance=null; }
    }
}
