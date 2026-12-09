using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace AreYouSure
{
    [Serializable] public sealed class AYSView
    {
        public string name;
        public Vector3 position,forward,up;
        public float fov,orthographicSize;
        public bool orthographic;
    }

    public sealed class AYSReview : MonoBehaviour
    {
        public AYSGame game;
        public AYSView[] views;
        public Material[] materials;
        public GameObject roof;
        public GameObject[] ceilings;
        readonly List<string> checks=new();
        readonly WaitForEndOfFrame end=new();
        string destination,mode;
        bool leave;

        void Start()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"--ays-review");
            if(i<0 || i+1>=args.Length)return;
            int j=Array.IndexOf(args,"--ays-review-mode");
            Begin(args[i+1],j>=0 && j+1<args.Length?args[j+1]:"all",true);
        }

        public void Begin(string folder,string reviewMode="all",bool quit=false)
        {
            if(game.Reviewing)return;
            mode=reviewMode;
            destination=folder;
            leave=quit;
            Directory.CreateDirectory(destination);
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Application.runInBackground=true;
            game.Reviewing=true;game.player.controls=false;
            Cursor.lockState=CursorLockMode.None;Cursor.visible=false;
            yield return null;
            if(mode=="layout-review")yield return AYSLayoutReview.Run(this);
            else if(mode=="stage08")yield return new AYSStage08Review(this,destination).Run();
            else if(mode=="display")yield return CheckDisplayMode();
            else if(mode=="stage05")yield return new AYSStage05Review(this,destination).Run();
            else if(mode=="stage07" || mode=="stage07-quick")yield return new AYSStage07Review(this,destination).Run(mode=="stage07-quick");
            else if(mode=="stage07-ui")yield return new AYSStage07InputReview(this,destination).Run();
            else if(mode=="model-polish")yield return new AYSModelPolishReview(this).Run();
            else if(mode=="stage07-native")yield return new AYSStage06EnvironmentReview(this).NativeWindow(destination);
            else if(mode=="stage06" || mode=="stage06-quick")yield return new AYSStage06Review(this,destination).Run(mode=="stage06-quick");
            else if(mode=="stage06-environment")yield return new AYSStage06EnvironmentReview(this).Capture();
            else if(mode=="stage06-native")yield return new AYSStage06EnvironmentReview(this).NativeWindow(destination);
            else if(mode!="benchmark")
            {
                if(mode!="gameplay") yield return CaptureEnvironment();
                if(mode!="images")
                {
                    yield return RunPlaythrough();
                    yield return CheckDoors();
                }
            }
            if(mode=="all")yield return CheckDevicesAtResolutions();
            if(mode=="all" && UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>())
                yield return new AYSStage05Review(this,destination).Run();
            if(mode=="benchmark" || mode=="all")yield return Measure();
            game.Reviewing=false;game.HideGui=false;
            File.WriteAllLines(Path.Combine(destination,"AYS_test_results.txt"),checks);
            if(leave) Application.Quit(checks.Any(x=>x.StartsWith("FAIL"))?3:0);
        }

        IEnumerator CheckDisplayMode()
        {
            var hud=FindFirstObjectByType<AYSHud>();
            Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.8f);
            var window=new Vector2Int(Screen.width,Screen.height);
            var native=Screen.currentResolution;
            game.StartRound();
            game.SetPause(true);
            yield return Capture("Ustawienia_Okno");
            hud.ToggleFullscreen();
            yield return new WaitForSecondsRealtime(.8f);
            Check("Pełny ekran w rozdzielczości monitora",
                Screen.fullScreenMode==FullScreenMode.FullScreenWindow && Screen.width==native.width && Screen.height==native.height);
            yield return Capture("Ustawienia_Pelny_ekran");
            hud.ToggleFullscreen();
            yield return new WaitForSecondsRealtime(.8f);
            Check("Powrót do poprzedniego rozmiaru okna",
                Screen.fullScreenMode==FullScreenMode.Windowed && Screen.width==window.x && Screen.height==window.y);
            game.SetPause(false);
        }

        internal IEnumerator Capture(string label)
        {
            yield return null;
            yield return end;
            ScreenCapture.CaptureScreenshot(Path.Combine(destination,label+".png"));
            yield return end;
            yield return null;
        }
        public bool SetShot(string name)
        {
            var v=views.FirstOrDefault(x=>x.name==name);
            if(v==null)return false;
            var cam=game.player.eye;
            cam.transform.SetPositionAndRotation(v.position,Quaternion.LookRotation(v.forward,v.up));
            cam.orthographic=v.orthographic;
            cam.orthographicSize=v.orthographicSize;
            cam.fieldOfView=Mathf.Clamp(v.fov,19,108);
            return true;
        }
        IEnumerator CaptureEnvironment()
        {
            game.HideGui=true;
            roof.SetActive(false);
            foreach(var x in ceilings)if(x)x.SetActive(false);
            var camera=game.player.eye;
            camera.transform.SetPositionAndRotation(new(-5.4f,24,-4.45f),Quaternion.Euler(90,0,0));
            camera.orthographic=true;camera.orthographicSize=6.9f;
            yield return Capture("01_Rzut");
            camera.orthographic=false;
            roof.SetActive(true);
            foreach(var x in ceilings)if(x)x.SetActive(true);
            var entries=new (string,string)[] {
                ("CAM_Bedroom_Desk","02_Sypialnia"),("CAM_PC_Detail","03_Biurko"),("CAM_PC_Detail","04_Komputer"),
                ("CAM_Phone_Detail","05_Telefon"),("CAM_LivingRoom_Sofa","06_Salon"),("CAM_TV_Detail","07_Telewizor"),
                ("CAM_Kitchen_Counter","08_Kuchnia"),("CAM_Newspaper_Detail","09_Gazeta"),("CAM_Radio_Detail","10_Radio"),
                ("CAM_Hall_Reverse","11_Hol"),("CAM_Hall_Eye_Level","12_Drzwi_i_okno"),("CAM_Window_Eye_Level","13_Widok_przez_okno"),
                ("CAM_Bathroom_Eye","14_Lazienka"),("CAM_Front_Entry","15_Otoczenie")
            };
            foreach(var item in entries)
            {
                bool exists=SetShot(item.Item1);Check("Kadr "+item.Item2,exists);
                if(exists)
                {
                    if(item.Item2=="03_Biurko")camera.fieldOfView=58;
                    yield return Capture(item.Item2);
                }
            }
            var compare=new[]{("CAM_Bedroom_Desk","Gabinet"),("CAM_LivingRoom_Sofa","Salon"),("CAM_Kitchen_Counter","Kuchnia"),("CAM_Hall_Eye_Level","Hol")};
            for(int j=0;j<4;j++)
            {
                int profile=j==0?3:j-1;
                game.style.Apply(profile);
                foreach(var p in compare)
                {
                    SetShot(p.Item1);
                    yield return Capture("Porownanie_"+p.Item2+"_"+new[]{"bazowy","A","B","C"}[j]);
                }
            }
            game.style.Apply(0);
            game.HideGui=false;
        }

        IEnumerator RunPlaythrough()
        {
            var data=game.Round.data;
            var opening=new HashSet<Source>();
            var firstProof=new HashSet<Source>();
            bool valid=true;
            for(int i=1;i<=180;i++)
            {
                var r=new ScenarioRound(data,i);
                opening.Add(r.openingSource);firstProof.Add(r.slots.Single(s=>s.story==data.keyEvidence[0].id).source);
                valid&=r.slots.Count==18 && r.slots.All(s=>s.content.compatible.Contains(s.source))
                    && data.keyEvidence.All(e=>r.slots.Count(s=>s.story==e.id)==1);
            }
            Check("180 seedów • dostępność i zgodność formatów, "+opening.Count+" źródła startu, "+firstProof.Count+" pozycje dowodu A",
                  valid && opening.Count>2 && firstProof.Count>2);
            foreach(var i in new[]{0,1,2,3})
            {
                var r=new ScenarioRound(data,101);
                r.Start();r.Tick(180);
                var report=r.Answer(i);
                Check("Odpowiedź "+(char)('A'+i)+" bez dowodów",report!=null && !report.supported && report.responsible==(i==1 || i==3));
            }
            var wrong=new ScenarioRound(data,909);
            wrong.Start();
            foreach(var slot in wrong.slots.Where(s=>data.keyEvidence.Contains(s.content)))
            {
                int idx=Array.FindIndex(slot.content.fragments,f=>!string.IsNullOrEmpty(f.fact));
                wrong.Toggle(slot.source,slot.content,idx);
            }
            wrong.Tick(180);
            var incorrect=wrong.Answer(0);
            Check("Odpowiedź błędna mimo obu dowodów",incorrect.supported && !incorrect.correct && !incorrect.responsible);
            var filler=new ScenarioRound(data,910);
            filler.Start();
            var fillerSlot=filler.slots.First(s=>data.filler.Contains(s.content));
            filler.Toggle(fillerSlot.source,fillerSlot.content,0);
            filler.Tick(180);
            var hold=filler.Answer(3);
            Check("Ostrożna reakcja po zapisaniu wypełniacza",hold.responsible && !hold.supported && hold.evidence.Length==1);
            game.ResetRound(742,180);
            game.StartRound();
            var c=game.player.eye;c.orthographic=false;
            foreach(var studio in game.stations)
            {
                var position=studio.playerPoint.position+Vector3.up*.015f;
                var direction=studio.transform.position-(position+Vector3.up*1.65f);
                game.player.PlaceForReview(position,direction);
                yield return null;
                bool started=game.TryStation(studio);
                Check("Interakcja "+studio.source,started);
                if(!started)continue;
                Check("Blokada szybkiego E "+studio.source,!game.TryStation(studio));
                yield return new WaitForSecondsRealtime(.57f);
                if(studio.source==Source.Phone)FindFirstObjectByType<AYSHud>().PreviewPhonePage(3);
                var viewNumber=(int)studio.source+16;
                yield return Capture(viewNumber.ToString("00")+"_Interakcja_"+studio.source);
                if(studio.source==Source.TV)
                {
                    game.SelectChannel(2);
                    Check("Zmiana kanału TV",game.Current==game.Round.Get(Source.TV,2));
                }
                if(studio.source==Source.Radio)
                {
                    game.SetFrequency(91);
                    Check("Radio pomiędzy stacjami ma zakłócenia",!game.Tuned && game.Current==null);
                    game.SetFrequency(94.2f);
                    Check("Transkrypcja 94,2 MHz",game.Tuned && game.Current==game.Round.Get(Source.Radio,1));
                }
                for(int j=0;j<3;j++)
                {
                    game.SelectChannel(j);
                    for(int i=0;i<game.Current.fragments.Length;i++)
                        if(!string.IsNullOrEmpty(game.Current.fragments[i].fact))
                        {
                            game.SaveFragment(i);
                            break;
                        }
                }
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.54f);
                Check("Powrót kamery "+studio.source,game.Station==null &&
                    Vector3.Distance(c.transform.position,game.player.transform.position+Vector3.up*game.player.eyeHeight)<.04f);
            }

            var walking=new[]{
                ("Hol",new Vector3(-5.72f,.02f,-1.47f),Vector3.back,1.76f),
                ("Gabinet",new Vector3(-3.13f,.02f,-3.39f),Vector3.back,1.23f),
                ("Salon",new Vector3(-5.31f,.02f,-3.41f),Vector3.back,1.23f),
                ("Kuchnia",new Vector3(-6.07f,.02f,-3.23f),Vector3.left,1.17f),
                ("Łazienka",new Vector3(-3.45f,.02f,-1.50f),Vector3.right,1.14f),
            };
            foreach(var step in walking)
            {
                game.player.PlaceForReview(step.Item2,step.Item3);
                yield return null;
                for(int j=0;j<26;j++) { game.player.Move(Vector2.up,false,step.Item4/26/2.5f);yield return null; }
                float moved=Vector3.Dot(game.player.transform.position-step.Item2,step.Item3);
                Check("Kontroler i przejście "+step.Item1+" ("+moved.ToString("0.00")+" m)",moved>step.Item4*.70f);
            }

            game.ToggleNotebook();
            yield return Capture("22_Zebranie_dowodu");
            Check("Dwa istotne fakty w notatniku",game.Round.evidence.Select(e=>e.factId).Distinct().Count()==2);
            var phone=game.stations.First(x=>x.source==Source.Phone);
            game.ToggleNotebook();
            var p=phone.playerPoint.position;
            game.player.PlaceForReview(p,phone.transform.position-p);
            game.TryStation(phone);
            game.Advance(180);
            Check("Timer wygasza interakcję z urządzeniem",game.Round.Phase==RoundPhase.Message && !game.Station);
            yield return Capture("23_Koncowy_SMS");
            game.Answer(1);
            Check("Ocena i rzeczywisty zapis raportu",game.Round.Result.correct && game.Round.Result.supported && File.Exists(game.ReportPath));
            if(File.Exists(game.ReportPath))File.Copy(game.ReportPath,Path.Combine(destination,"Raport_nauczyciela_przyklad.json"),true);
            yield return Capture("24_Analiza");
        }

        IEnumerator CheckDoors()
        {
            var doors=FindObjectsByType<AYSDoor>(FindObjectsSortMode.None).Where(door=>!door.IsCabinet).ToArray();
            Check("Cztery drzwi wewnętrzne i jedno wejście",doors.Length==5 && doors.Count(d=>d.Locked)==1);
            var entry=doors.FirstOrDefault(d=>d.Locked);
            if(entry)
            {
                var point=entry.GetComponent<BoxCollider>().bounds.center;
                bool ray=Physics.Raycast(point+Vector3.back*.64f,Vector3.forward,out var hit,1.3f) && hit.collider.GetComponent<AYSDoor>()==entry;
                Check("Wejście pozostaje zamknięte z kolizją",entry.Openness==0 && !entry.Toggle() && ray);
            }
            game.player.PlaceForReview(new Vector3(-5.3f,.02f,-1.7f),Vector3.back);
            foreach(var door in doors.Where(d=>!d.Locked))
            {
                if(!door.TargetOpen){door.Toggle();yield return new WaitForSecondsRealtime(.95f);}
                Vector3 center=door.GetComponent<BoxCollider>().bounds.center;
                door.Toggle();yield return new WaitForSecondsRealtime(1.05f);
                Check("Zamknięcie i ruch collidera "+door.name,door.Openness<.025f &&
                    Vector3.Distance(center,door.GetComponent<BoxCollider>().bounds.center)>.3f);
                door.Toggle();yield return new WaitForSecondsRealtime(1.05f);
                Check("Otwarcie "+door.name,door.Openness>.97f);
                if(door.Openness<.97f)continue;
                door.Toggle();yield return new WaitForSecondsRealtime(.19f);
                float moving=door.Openness;
                door.Toggle();yield return new WaitForSecondsRealtime(.08f);
                Check("Odwrócenie kierunku bez przeskoku "+door.name,moving>.04f && moving<.96f && Mathf.Abs(door.Openness-moving)<.34f);
                yield return new WaitForSecondsRealtime(.92f);
            }
            var test=doors.FirstOrDefault(d=>d.name.Contains("_LivingRoom_"));
            if(test && test.TargetOpen)
            {
                test.Toggle();yield return new WaitForSecondsRealtime(1.02f);
                var p=test.CenterAt(.57f);p.y=.02f;
                game.player.PlaceForReview(p,Vector3.forward);
                test.Toggle();yield return new WaitForSecondsRealtime(.95f);
                Check("Drzwi zatrzymują się na graczu",test.Openness<.84f && Vector3.Distance(game.player.transform.position,p)<.04f);
                game.player.PlaceForReview(new Vector3(-5.4f,.02f,-1.6f),Vector3.back);
                yield return new WaitForSecondsRealtime(1.05f);
                Check("Skrzydło wznawia ruch po zejściu z toru",test.Openness>.97f);
            }
        }

        IEnumerator CheckDevicesAtResolutions()
        {
            var ui=FindFirstObjectByType<AYSHud>();
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.65f);
                Check($"Rozdzielczość urządzeń {size.x}×{size.y}",Screen.width==size.x && Screen.height==size.y);
                var data=game.Round.data;
                foreach(var station in game.stations)
                {
                    var scenario=SampleSource(data,station.source,out int displayChannel);
                    game.ResetRound(scenario.seed,180);game.StartRound();
                    var p=station.playerPoint.position+Vector3.up*.015f;
                    game.player.PlaceForReview(p,station.transform.position-(p+Vector3.up*game.player.eyeHeight));
                    if(!game.TryStation(station)){Check($"UI {station.source} {size.x}",false);continue;}
                    yield return new WaitForSecondsRealtime(.52f);
                    if(station.source==Source.Phone)
                    {
                        if(size.x==1920)
                        {
                            var phoneViews=new[]{"Blokada","Pulpit","Powiadomienia","SMS","Spolecznosc","Profil","Polaczenie"};
                            for(int page=0;page<phoneViews.Length;page++)
                            {
                                if(page==3 || page==4 || page==6)game.SelectChannel(page==3?0:page==4?1:2);
                                ui.PreviewPhonePage(page);
                                yield return Capture("Telefon_"+phoneViews[page]);
                            }
                        }
                        ui.PreviewPhonePage(4);
                    }
                    game.SelectChannel(displayChannel);
                    yield return Capture($"UI_{size.x}_{station.source}");
                    int count=game.Round.evidence.Count;
                    game.SaveFragment(0);
                    Check($"UI {station.source} {size.x} i zapis fragmentu",game.Current!=null && game.Round.evidence.Count==count+1);
                    game.ExitStation();yield return new WaitForSecondsRealtime(.54f);
                }
            }
        }

        static ScenarioRound SampleSource(ScenarioData data,Source source,out int channel)
        {
            string interesting=source==Source.Phone ? "viral" : source==Source.TV || source==Source.Newspaper ? "archive" : "observatory";
            for(int seed=1;seed<256;seed++)
            {
                var round=new ScenarioRound(data,seed);
                var slot=round.slots.FirstOrDefault(s=>s.source==source && s.story==interesting && (source!=Source.Phone || s.slot==1));
                if(slot==null)continue;
                channel=slot.slot;
                return round;
            }
            channel=0;
            return new ScenarioRound(data,742);
        }

        IEnumerator Measure()
        {
            game.HideGui=true;
            SetShot("CAM_Hall_Eye_Level");
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
                foreach(var school in new[]{false,true})
                {
                    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                    game.style.SetSchool(school);
                    yield return new WaitForSecondsRealtime(1.6f);
                    double time=0,cpu=0,gpu=0;
                    int frames=0,nCpu=0,nGpu=0;
                    var timings=new FrameTiming[1];
                    using var draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
                    using var triangles=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
                    double until=Time.realtimeSinceStartupAsDouble+3;
                    while(Time.realtimeSinceStartupAsDouble<until)
                    {
                        FrameTimingManager.CaptureFrameTimings();
                        yield return null;
                        if(FrameTimingManager.GetLatestTimings(1,timings)>0)
                        {
                            if(timings[0].cpuFrameTime>0){cpu+=timings[0].cpuFrameTime;nCpu++;}
                            if(timings[0].gpuFrameTime>0){gpu+=timings[0].gpuFrameTime;nGpu++;}
                        }
                        time+=Time.unscaledDeltaTime;frames++;
                    }
                    string G(double measurement,int n)=>n==0?"niedostępny":(measurement/n).ToString("0.0")+" ms";
                    checks.Add($"PERF {Screen.width}×{Screen.height} {(school?"School":"Quality")} | {frames/time:0.0} FPS | CPU {G(cpu,nCpu)} | GPU {G(gpu,nGpu)} | draw calls {(draw.Valid?draw.LastValue:-1)} | tris {(triangles.Valid?triangles.LastValue:-1)} | pamięć Unity {Profiler.GetTotalAllocatedMemoryLong()/1048576} MiB");
                }
        }
        internal void Check(string check,bool success) { checks.Add((success?"OK   ":"FAIL ")+check); }
    }
}

