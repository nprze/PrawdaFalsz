using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSStage06Review
    {
        readonly AYSReview review;
        readonly AYSGame game;
        readonly string destination;
        static readonly string[] Ids={"0_Oryginal","1_Classic","2_Organic","3_Obra","4_Printed","5_Analog"};
        static readonly Vector2Int[] Sizes={new(1280,720),new(1366,768),new(1600,900),new(1920,1080),new(1457,817)};

        internal AYSStage06Review(AYSReview review,string destination)
        {
            this.review=review;
            game=review.game;
            this.destination=destination;
        }

        internal IEnumerator Run(bool quick)
        {
            const string graphicsKey="AYS.graphics.v06";
            const string displayKey="AYS.display.v06";
            string originalGraphics=PlayerPrefs.GetString(graphicsKey,null);
            string originalDisplay=PlayerPrefs.GetString(displayKey,null);
            int previousVSync=QualitySettings.vSyncCount, previousFps=Application.targetFrameRate;
            try
            {
                AYSGraphics.ResetAll();
                game.ResetRound(742,180);
                game.StartRound();
                game.style.Apply(1);
                game.style.SetSchool(false);
                QualitySettings.vSyncCount=0;
                Application.targetFrameRate=-1;
                if(!Application.isEditor)
                {
                    Screen.SetResolution(1600,900,FullScreenMode.Windowed);
                    yield return new WaitForSecondsRealtime(.8f);
                }
                game.HideGui=true;
                var views=new[]
                {
                    ("CAM_Bedroom_Desk","Biurko"),("CAM_LivingRoom_Sofa","Salon"),("CAM_Kitchen_Counter","Kuchnia"),
                    ("CAM_Hall_Eye_Level","Hol"),("CAM_Window_Eye_Level","Okno")
                };
                foreach(var (view,name) in views)
                {
                    var found=review.SetShot(view);
                    review.Check("Punkt kamery "+name,found);
                    if(!found)continue;
                    for(int i=0;i<Ids.Length;i++)
                    {
                        AYSGraphics.Filter=(AYSFilter)i;
                        yield return review.Capture(name+"_"+Ids[i]);
                    }
                }
                CheckProfiles();
                yield return CheckPixels();
                if(!quick)yield return VerifyControls();
                yield return CheckDevices();
                yield return CaptureMenu();
                yield return CheckDisplay(quick);
                if(!quick)yield return Measure();
                review.Check("Brak zmian zapisów scenariusza podczas regulacji",game.Round.evidence.Count==0);
            }
            finally
            {
                Restore(graphicsKey,originalGraphics);
                Restore(displayKey,originalDisplay);
                PlayerPrefs.Save();
                AYSGraphics.Reload();
                QualitySettings.vSyncCount=previousVSync;
                Application.targetFrameRate=previousFps;
                game.HideGui=false;
                game.SetPause(false);
            }
        }

        static void Restore(string key,string existing)
        {
            if(string.IsNullOrEmpty(existing))PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key,existing);
        }

        void CheckProfiles()
        {
            AYSGraphics.ResetAll();
            var classic=AYSGraphics.Profile(AYSFilter.Classic);
            var organic=AYSGraphics.Profile(AYSFilter.Organic);
            classic.intensity=.22f;
            classic.bayer=8;
            classic.levels=9;
            organic.pattern=5;
            AYSGraphics.Filter=AYSFilter.Organic;
            AYSGraphics.Pixelation=true;
            AYSGraphics.VirtualHeight=480;
            AYSGraphics.Changed();
            AYSGraphics.Save();
            AYSGraphics.Reload();
            review.Check("Odczyt zapisu wszystkich niezależnych profili i pixelizacji",
                AYSGraphics.Filter==AYSFilter.Organic && AYSGraphics.Profile(AYSFilter.Organic).pattern==5 &&
                AYSGraphics.Profile(AYSFilter.Classic).bayer==8 && AYSGraphics.Profile(AYSFilter.Classic).levels==9 &&
                Mathf.Abs(AYSGraphics.Profile(AYSFilter.Classic).intensity-.22f)<.001f && AYSGraphics.Pixelation && AYSGraphics.VirtualHeight==480);
            AYSGraphics.ResetFilter();
            review.Check("Reset aktywnego profilu zachowuje pozostałe profile",
                AYSGraphics.Profile(AYSFilter.Organic).pattern==1 && AYSGraphics.Profile(AYSFilter.Classic).bayer==8);
            AYSGraphics.ResetAll();
            review.Check("Reset całej grafiki",AYSGraphics.Filter==AYSFilter.Off && !AYSGraphics.Pixelation &&
                AYSGraphics.Profile(AYSFilter.Classic).levels==16);
        }

        IEnumerator CheckPixels()
        {
            review.SetShot("CAM_PC_Detail");
            AYSGraphics.Filter=AYSFilter.Off;
            yield return review.Capture("Piksele_natywne");
            AYSGraphics.Pixelation=true;
            foreach(int height in AYSGraphics.VirtualHeights)
            {
                AYSGraphics.VirtualHeight=height;
                if(height==360 || height==540 || height==0)yield return review.Capture("Piksele_"+height);
                review.Check($"Pixelizacja {height}p bez filtra i z zachowaniem natywnego okna",
                    AYSGraphics.Renders(Screen.height)==(height>0 && height<Screen.height));
            }
            AYSGraphics.Pixelation=false;
            AYSGraphics.Filter=AYSFilter.Organic;
            yield return review.Capture("Organiczny_stop_A");
            yield return new WaitForSecondsRealtime(.28f);
            yield return review.Capture("Organiczny_stop_B");
            var cam=game.player.eye.transform;
            var saved=cam.position;
            var right=cam.right;
            for(int i=0;i<6;i++)
            {
                cam.position=saved+right*(.03f*i);
                yield return review.Capture($"Ruch_{i}");
            }
            cam.position=saved;
            AYSGraphics.Filter=AYSFilter.Classic;
            var p=AYSGraphics.Profile(AYSFilter.Classic);
            p.intensity=1; p.levels=7;
            foreach(int n in new[]{2,4,8})
            {
                p.bayer=n;
                yield return review.Capture("Bayer_"+n);
            }
            var references=new[]{AYSFilter.Classic,AYSFilter.Organic,AYSFilter.TwoTone,AYSFilter.Halftone,AYSFilter.Shadows};
            foreach(var filter in references)
            {
                AYSGraphics.Filter=filter;
                yield return review.Capture($"Parametry_{filter}_przed");
                var profile=AYSGraphics.Profile(filter);
                profile.intensity=.98f;
                profile.pattern=6;
                profile.levels=6;
                profile.quantization=.9f;
                profile.saturation=1.48f;
                profile.contrast=1.35f;
                profile.monochrome=.55f;
                profile.twoTone=true; profile.organicPattern=false;
                profile.dark=new(.07f,.13f,.043f); profile.light=new(.91f,.93f,.64f);
                profile.dotAngle=21; profile.dotSize=1.35f; profile.sharpDots=true;
                profile.shadowWeight=.99f; profile.midWeight=.9f; profile.lightWeight=.62f;
                profile.shadowEnd=.43f; profile.midEnd=.78f; profile.transition=.22f;
                yield return review.Capture($"Parametry_{filter}_po");
            }
        }

        IEnumerator CheckDevices()
        {
            game.HideGui=false;
            var hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
            foreach(var station in game.stations)
            {
                var p=station.playerPoint.position+Vector3.up*.015f;
                game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
                bool open=game.TryStation(station);
                yield return new WaitForSecondsRealtime(.8f);
                review.Check("Czytelna interakcja "+station.source,open && !game.player.Busy && game.Current!=null);
                if(!open)continue;
                if(station.source==Source.Phone)hud.PreviewPhonePage(3);
                AYSGraphics.Filter=AYSFilter.Off;
                AYSGraphics.Pixelation=false;
                yield return review.Capture($"UI_{station.source}_Oryginal");
                AYSGraphics.Filter=AYSFilter.TwoTone;
                AYSGraphics.Pixelation=true;
                AYSGraphics.VirtualHeight=360;
                yield return review.Capture($"UI_{station.source}_Mocny");
                if(station.source==Source.Phone)
                {
                    game.SelectChannel(1);
                    hud.PreviewPhonePage(4);
                    yield return review.Capture("UI_Phone_Spolecznosc_Mocny");
                }
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.55f);
            }
            AYSGraphics.Pixelation=false;
            game.Advance(180);
            yield return review.Capture("UI_SMS_koncowy_Mocny");
            game.Round.Answer(1);
            yield return review.Capture("UI_Analiza_Mocny");
            game.ResetRound(742,180);
            game.StartRound();
        }

        IEnumerator VerifyControls()
        {
            AYSGraphics.ResetAll();
            game.HideGui=true;
            review.SetShot("CAM_PC_Detail");
            var classic=AYSFilter.Classic;
            var organic=AYSFilter.Organic;
            var tone=AYSFilter.TwoTone;
            var printed=AYSFilter.Halftone;
            var shadows=AYSFilter.Shadows;
            var cases=new (AYSFilter filter,string name,Action<AYSFilterProfile> change)[]
            {
                (classic,"Intensywność",p=>p.intensity=1),
                (classic,"Wielkość wzoru",p=>p.pattern=8),
                (classic,"Poziomy tonalne",p=>p.levels=5),
                (classic,"Kwantyzacja",p=>p.quantization=0),
                (classic,"Saturacja",p=>p.saturation=1.5f),
                (classic,"Kontrast",p=>p.contrast=1.48f),
                (classic,"Monochromatyczność",p=>p.monochrome=1),
                (classic,"Macierz Bayera",p=>p.bayer=2),
                (organic,"Skala Blue Noise",p=>p.pattern=6),
                (tone,"Własny ciemny ton R",p=>p.dark.r=.70f),
                (tone,"Własny ciemny ton G",p=>p.dark.g=.65f),
                (tone,"Własny ciemny ton B",p=>p.dark.b=.58f),
                (tone,"Własny jasny ton R",p=>p.light.r=.50f),
                (tone,"Własny jasny ton G",p=>p.light.g=.44f),
                (tone,"Własny jasny ton B",p=>p.light.b=.29f),
                (tone,"Paleta dwutonowa",p=>p.twoTone=true),
                (tone,"Wzór Bayer / Blue Noise",p=>p.organicPattern=false),
                (printed,"Średnica punktów",p=>p.dotSize=.47f),
                (printed,"Kąt rastra",p=>p.dotAngle=14),
                (printed,"Ostre / miękkie punkty",p=>p.sharpDots=true),
                (shadows,"Wpływ na cienie",p=>p.shadowWeight=0),
                (shadows,"Wpływ na półcienie",p=>p.midWeight=0),
                (shadows,"Wpływ na światła",p=>p.lightWeight=1),
                (shadows,"Granica cieni",p=>p.shadowEnd=.15f),
                (shadows,"Granica półcieni",p=>p.midEnd=.43f),
                (shadows,"Miękkość przejścia",p=>p.transition=.28f)
            };
            foreach(var (filter,name,change) in cases)
            {
                AYSGraphics.Filter=filter;
                AYSGraphics.ResetFilter();
                yield return null;
                yield return new WaitForEndOfFrame();
                uint before=ImageChecksum();
                change(AYSGraphics.Profile(filter));
                yield return null;
                yield return new WaitForEndOfFrame();
                review.Check("Regulacja zmienia piksele · "+name,before!=ImageChecksum());
            }
            AYSGraphics.ResetAll();
            AYSGraphics.Filter=AYSFilter.TwoTone;
            var extreme=AYSGraphics.Profile(AYSFilter.TwoTone);
            extreme.pattern=6; extreme.intensity=1; extreme.twoTone=true;
            extreme.dark=new(.07f,.13f,.043f); extreme.light=new(.91f,.93f,.64f);
        }

        static uint ImageChecksum()
        {
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            var pixels=frame.GetPixels32();
            uint hash=2166136261;
            for(int i=17;i<pixels.Length;i+=37)
            {
                Color32 p=pixels[i];
                hash=(hash^((uint)p.r | (uint)p.g<<8 | (uint)p.b<<16))*16777619;
            }
            UnityEngine.Object.Destroy(frame);
            return hash;
        }

        IEnumerator CaptureMenu()
        {
            var hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
            game.HideGui=false;
            game.SetPause(true);
            review.SetShot("CAM_Bedroom_Desk");
            AYSGraphics.ResetAll();
            AYSGraphics.Filter=AYSFilter.Classic;
            hud.SendMessage("OpenGraphics");
            yield return review.Capture("Menu_Styl_obrazu");
            AYSGraphics.Bypass=true;
            yield return review.Capture("Menu_Podglad_oryginalu");
            review.Check("Podgląd oryginału nie zmienia wybranego profilu",AYSGraphics.Filter==AYSFilter.Classic && !AYSGraphics.Renders(Screen.height));
            AYSGraphics.Bypass=false;
            hud.SendMessage("CloseGraphics");
            game.SetPause(false);
        }

        IEnumerator CheckDisplay(bool quick)
        {
            var display=AYSDisplaySettings.Instance;
            review.Check("Kontroler wyświetlania podłączony",display);
            if(Application.isEditor)yield break;
            foreach(var size in Sizes)
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.55f);
                review.Check($"Rozmiar interfejsu {size.x} × {size.y}",Screen.width==size.x && Screen.height==size.y);
                var station=Array.Find(game.stations,s=>s.source==Source.Phone);
                var p=station.playerPoint.position+Vector3.up*.015f;
                game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
                bool open=game.TryStation(station);
                yield return new WaitForSecondsRealtime(.65f);
                review.Check($"Telefon po zmianie rozmiaru {size.x} × {size.y}",open && game.Current!=null);
                if(open)
                {
                    yield return review.Capture($"Rozmiar_{Screen.width}x{Screen.height}");
                    game.ExitStation();
                    yield return new WaitForSecondsRealtime(.55f);
                }
            }
            var original=AYSDisplaySettings.Actual;
            AYSGraphics.Filter=AYSFilter.Organic;
            var native=Screen.currentResolution;
            display.Trial(new(FullScreenMode.FullScreenWindow,native.width,native.height));
            yield return new WaitForSecondsRealtime(.9f);
            review.Check("Tryb bez ramek i zachowanie profilu",Screen.fullScreenMode==FullScreenMode.FullScreenWindow &&
                display.Pending && AYSGraphics.Filter==AYSFilter.Organic);
            display.Confirm();
            review.Check("Potwierdzenie trybu ekranu",!display.Pending);
            display.Trial(original);
            yield return new WaitForSecondsRealtime(.9f);
            display.Confirm();
            var exclusive=new AYSDisplaySettings.Display(FullScreenMode.ExclusiveFullScreen,native.width,native.height);
            display.Trial(exclusive);
            yield return new WaitForSecondsRealtime(1.0f);
            bool exclusiveActive=Screen.fullScreenMode==FullScreenMode.ExclusiveFullScreen;
            review.Check(exclusiveActive?"Przełączenie na wyłączny pełny ekran":"Wyłączny tryb niedostępny dla sterownika · rozpoznany pełny ekran bez ramek",
                exclusiveActive || display.UsingBorderlessFallback);
            if(!quick)yield return new WaitForSecondsRealtime(11.45f);
            else display.Revert();
            yield return new WaitForSecondsRealtime(.9f);
            review.Check("Powrót do okna po braku potwierdzenia",!display.Pending && original.Equals(AYSDisplaySettings.Actual));
            display.Cap=60; display.VSync=true;
            review.Check("Limit 60 FPS i ustawienie VSync",Application.targetFrameRate==60 && QualitySettings.vSyncCount==1);
            display.ResetFrameRate();
            review.Check("Reset VSync i limitu",Application.targetFrameRate==-1 && QualitySettings.vSyncCount==0);
        }

        IEnumerator Measure()
        {
            game.HideGui=true;
            AYSGraphics.ResetAll();
            review.SetShot("CAM_Hall_Eye_Level");
            string[] results=new string[13];
            results[0]=$"{SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType}";
            int index=1;
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.65f);
                for(int f=0;f<Ids.Length;f++)
                {
                    AYSGraphics.Filter=(AYSFilter)f;
                    yield return new WaitForSecondsRealtime(.45f);
                    var timing=new FrameTiming[1];
                    float start=Time.realtimeSinceStartup;
                    int count=0,timed=0;
                    double gpu=0,cpu=0;
                    while(Time.realtimeSinceStartup-start<2.3f)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        count++;
                        if(FrameTimingManager.GetLatestTimings(1,timing)==0 || timing[0].gpuFrameTime<=0)continue;
                        gpu+=timing[0].gpuFrameTime;
                        cpu+=timing[0].cpuFrameTime;
                        timed++;
                    }
                    string durations=timed>0?$"GPU {gpu/timed:F3} ms | CPU {cpu/timed:F3} ms":"GPU / CPU brak pomiaru";
                    results[index++]=$"{Screen.width} × {Screen.height} | {AYSGraphics.Names[f]} | {durations} | {count/(Time.realtimeSinceStartup-start):F1} FPS | {timed} próbek GPU";
                }
            }
            File.WriteAllLines(Path.Combine(destination,"GPU_Frame_Time.txt"),results);
            review.Check("Pomiary GPU obu rozdzielczości",Array.TrueForAll(results,line=>line!=null && !line.Contains("brak pomiaru")));
        }
    }
}
