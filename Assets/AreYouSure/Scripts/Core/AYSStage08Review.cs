using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AreYouSure
{
    internal sealed class AYSStage08Review
    {
        readonly AYSReview review;
        readonly AYSGame game;
        readonly string folder;
        readonly List<string> measurements=new(){"width,height,probe,fps,cpu_ms,gpu_ms,draw_calls,triangles"};
        AYSInteractionFocus Focus=>game.GetComponent<AYSInteractionFocus>();

        internal AYSStage08Review(AYSReview review,string folder)
        {
            this.review=review;
            game=review.game;
            this.folder=folder;
        }

        internal IEnumerator Run()
        {
            AYSGraphics.Bypass=true;
            game.style.SetSchool(false);
            game.style.Apply(0);
            game.HideGui=true;
            foreach(var item in new[]{
                ("CAM_LivingRoom_Sofa","01_Salon"),("CAM_Bedroom_Desk","04_Sypialnia"),
                ("CAM_Kitchen_Counter","07_Kuchnia"),("CAM_Hall_Eye_Level","08_Hol"),("CAM_Bathroom_Eye","09_Lazienka")})
            {
                var ok=review.SetShot(item.Item1);
                review.Check("Kadr "+item.Item2,ok);
                if(ok)yield return review.Capture(item.Item2);
            }
            review.SetShot("CAM_LivingRoom_Sofa");
            game.style.Apply(3);
            yield return review.Capture("10_Salon_Bez_stylizacji");
            game.style.Apply(0);
            yield return review.Capture("11_Salon_Sketchbook_bez_ditheringu");
            review.Check("Dithering i pikselizacja wyłączone w porównaniu",!AYSGraphics.Renders(Screen.height));
            game.HideGui=false;
            int seed=FindDemoRound();
            game.ResetRound(seed,180);
            game.StartRound();

            var captures=new[]{
                (Source.TV,"02_Telewizor"),(Source.Radio,"03_Radio"),(Source.Window,"05_Okno"),
                (Source.Newspaper,"06_Gazeta"),(Source.Phone,"12_Telefon"),(Source.Computer,"13_Komputer")};
            foreach(var item in captures)
            {
                var station=game.stations.Single(s=>s.source==item.Item1);
                var p=station.playerPoint.position+Vector3.up*.016f;
                game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
                bool open=game.TryStation(station);
                review.Check("Dostęp do "+item.Item1,open);
                if(!open)continue;
                for(int i=0;i<3;i++)
                {
                    var story=game.Round.Get(item.Item1,i);
                    bool visual=item.Item1 is Source.TV or Source.Newspaper && story.fragments.Any(f=>f.Visual);
                    bool conversation=item.Item1==Source.Window && story.fragments.Length>=2;
                    if(!visual && !conversation)continue;
                    game.SelectChannel(i);
                    break;
                }
                yield return new WaitForSecondsRealtime(.88f);
                yield return review.Capture(item.Item2);
                review.Check("Ostrość aktywna podczas "+item.Item1,Focus && Focus.Active);
                review.Check("Pozycja kamery "+item.Item1,Vector3.Distance(station.cameraPoint.position,game.player.eye.transform.position)<.095);
                if(item.Item1==Source.Window)
                {
                    var cast=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
                    var hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
                    bool both=true;
                    for(int i=0;i<2;i++)
                    {
                        var head=cast.SpeakerHead(i).position;
                        var projected=game.player.eye.WorldToViewportPoint(head);
                        both&=projected.x>.04f&&projected.x<.96f&&projected.y>.18f&&projected.y<.85f&&
                            hud.CanSeeWorld(game.player.eye.transform.position,head);
                    }
                    review.Check("Obie twarze są widoczne przez okno",both);
                    hud.AdvanceWindow(1);
                    yield return review.Capture("14_Okno_drugi_rozmowca");
                }
                if(item.Item1==Source.Newspaper)
                {
                    yield return new WaitForEndOfFrame();
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    Color rendered=frame.GetPixel((int)(frame.width*.22f),(int)(frame.height*.726f));
                    UnityEngine.Object.Destroy(frame);
                    review.Check("Fizyczna gazeta po lewej widoczna w wyrenderowanym kadrze",GameObject.Find("Held folded newsprint")&&
                        Focus.PageRect.x>.01f&&Focus.PageRect.xMax<.52f&&Focus.PageRect.height>.39f&&rendered.r>.62f&&rendered.g>.57f);
                }
                if(item.Item1==Source.Radio)
                {
                    var a=game.player.eye.WorldToViewportPoint(station.tuningKnob.position);
                    var b=game.player.eye.WorldToViewportPoint(station.volumeKnob.position);
                    review.Check("Oba pokrętła radia widoczne nad transkrypcją",a.z>0&&b.z>0&&a.y>.22f&&b.y>.22f);
                }
                if(item.Item1==Source.Radio||item.Item1==Source.TV||item.Item1==Source.Window)
                {
                    float previous=AYSSketchSettings.Current.focus;
                    AYSSketchSettings.Current.focus=0;
                    yield return new WaitForSecondsRealtime(.47f);
                    review.Check("Rozmycie wyłączalne w "+item.Item1,!Focus.Active);
                    yield return review.Capture(item.Item2+"_bez_rozmycia");
                    AYSSketchSettings.Current.focus=previous;
                }
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.82f);
                review.Check("Powrót do FPP po "+item.Item1,!game.Station&&!game.player.Busy&&!Focus.Active);
            }
            yield return Measure();
            AYSGraphics.Bypass=false;
        }

        int FindDemoRound()
        {
            int best=0,bestScore=-1;
            for(int i=101;i<400;i++)
            {
                var round=new ScenarioRound(game.Round.data,i);
                int score=0;
                if(round.slots.Any(s=>s.source==Source.TV&&s.content.fragments.Any(f=>f.Visual)))score+=4;
                if(round.slots.Any(s=>s.source==Source.Newspaper&&s.content.fragments.Any(f=>f.Visual)))score+=2;
                if(round.slots.Any(s=>s.source==Source.Window&&s.content.fragments.Length>=2))score+=1;
                if(score==7)return i;
                if(score>bestScore){bestScore=score;best=i;}
            }
            return best;
        }

        IEnumerator Measure()
        {
            game.HideGui=true;
            game.style.SetSchool(false);
            var eye=game.player.eye;
            var urp=eye.GetUniversalAdditionalCameraData();
            var settings=AYSSketchSettings.Current;
            var cast=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
            var actors=new[]{cast.marta.root.gameObject,cast.kamil.root.gameObject,
                GameObject.Find("Pozycja siedząca • Marta"),GameObject.Find("Pozycja siedząca • Kamil")};
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            float normalFocus=settings.focus,normalPaint=settings.paint,normalInk=settings.ink;
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(1.1f);
                review.Check("Rozdzielczość "+size.x+" × "+size.y,Screen.width==size.x&&Screen.height==size.y);
                review.SetShot("CAM_LivingRoom_Sofa");
                yield return Sample("salon_sketchbook");
                settings.paint=0;game.style.Apply(0);
                yield return Sample("salon_bez_modulacji_pigmentu");
                settings.paint=normalPaint;settings.ink=0;game.style.Apply(0);
                yield return Sample("salon_bez_konturow");
                settings.ink=normalInk;game.style.Apply(0);
                urp.renderPostProcessing=false;
                yield return Sample("salon_bez_postprocessingu");
                urp.renderPostProcessing=true;
                var station=game.stations.Single(s=>s.source==Source.Window);
                var p=station.playerPoint.position+Vector3.up*.016f;
                game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
                if(!game.TryStation(station))continue;
                yield return new WaitForSecondsRealtime(.86f);
                yield return Sample("okno_rozmycie_i_npc");
                settings.focus=0;
                yield return Sample("okno_bez_rozmycia");
                foreach(var actor in actors)actor.SetActive(false);
                yield return Sample("okno_bez_rozmycia_i_npc");
                foreach(var actor in actors)actor.SetActive(true);
                settings.focus=normalFocus;
                game.style.SetSchool(true);
                yield return Sample("okno_school");
                game.style.SetSchool(false);
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.72f);
            }
            File.WriteAllLines(Path.Combine(folder,"Stage08_performance.csv"),measurements);
        }

        IEnumerator Sample(string name)
        {
            yield return new WaitForSecondsRealtime(.52f);
            using var draw=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            using var tris=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            int frames=0,cpuSamples=0,gpuSamples=0;
            double elapsed=0,cpu=0,gpu=0;
            var timings=new FrameTiming[1];
            double until=Time.realtimeSinceStartupAsDouble+1.65;
            while(Time.realtimeSinceStartupAsDouble<until)
            {
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                elapsed+=Time.unscaledDeltaTime;
                frames++;
                if(FrameTimingManager.GetLatestTimings(1,timings)==0)continue;
                if(timings[0].cpuFrameTime>0){cpu+=timings[0].cpuFrameTime;cpuSamples++;}
                if(timings[0].gpuFrameTime>0){gpu+=timings[0].gpuFrameTime;gpuSamples++;}
            }
            string N(double x,int n)=>n==0?"":(x/n).ToString("F3",CultureInfo.InvariantCulture);
            measurements.Add($"{Screen.width},{Screen.height},{name},{N(frames/elapsed,1)},{N(cpu,cpuSamples)},{N(gpu,gpuSamples)},{draw.LastValue},{tris.LastValue}");
        }
    }
}
