using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSStage07Review
    {
        readonly AYSReview review;
        readonly AYSGame game;
        readonly string folder;
        readonly AYSHud hud;

        internal AYSStage07Review(AYSReview review,string folder)
        {
            this.review=review;
            game=review.game;
            this.folder=folder;
            hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
        }

        internal IEnumerator Run(bool quick)
        {
            var oldFilter=AYSGraphics.Filter;
            var oldPixel=AYSGraphics.Pixelation;
            int oldHeight=AYSGraphics.VirtualHeight;
            try
            {
                AYSGraphics.Bypass=true;
                int seed=SampleSeed();
                game.ResetRound(seed,180);
                yield return review.Capture("Briefing");
                game.StartRound();
                game.HideGui=false;
                yield return ReviewPoses();
                foreach(var source in Enum.GetValues(typeof(Source)).Cast<Source>())
                    yield return Interact(source);
                yield return CaptureArchive();
                yield return CaptureAnalysis();
                yield return CaptureNewsPhoto();
                if(!quick)yield return EffectsAndSizes();
            }
            finally
            {
                AYSGraphics.Filter=oldFilter;
                AYSGraphics.Pixelation=oldPixel;
                AYSGraphics.VirtualHeight=oldHeight;
                AYSGraphics.Bypass=false;
                game.HideGui=false;
            }
        }

        int SampleSeed()
        {
            for(int seed=1;seed<1200;seed++)
            {
                var test=new ScenarioRound(game.Round.data,seed);
                if(test.Get(Source.Phone,1).id=="viral" &&
                   test.slots.Any(p=>p.source==Source.Computer&&p.story=="observatory")&&
                   test.slots.Any(p=>p.source==Source.TV&&p.story=="archive")&&
                   Enumerable.Range(0,3).Any(i=>test.Get(Source.Window,i).fragments.Length>1))return seed;
            }
            return 742;
        }

        IEnumerator CaptureNewsPhoto()
        {
            int seed=0,channel=0;
            for(int i=1;i<200;i++)
            {
                var test=new ScenarioRound(game.Round.data,i);
                var pos=test.slots.Find(s=>s.source==Source.Newspaper&&s.story=="archive");
                if(pos==null)continue;
                seed=i;channel=pos.slot;break;
            }
            if(seed==0)yield break;
            game.ResetRound(seed,180);
            game.StartRound();
            var station=At(Source.Newspaper);
            Approach(station);
            if(!game.TryStation(station))yield break;
            game.SelectChannel(channel);
            yield return new WaitForSecondsRealtime(.72f);
            yield return review.Capture("Gazeta_Rozkladowka_Zdjecie");
            game.ExitStation();
            yield return new WaitForSecondsRealtime(.67f);
        }

        IEnumerator ReviewPoses()
        {
            var chair=GameObject.Find("S04V_OfficeChair_Structure").GetComponent<Renderer>();
            var col=GameObject.Find("COL_OfficeChair_Stage07").GetComponent<BoxCollider>();
            review.Check("Collider krzesła podąża za modelem",Vector3.Distance(chair.bounds.center,col.bounds.center)<.002f);
            var shelf=GameObject.Find("SM_Hallway_KeyShelf_01").GetComponent<Renderer>().bounds;
            var phone=GameObject.Find("S04V_Smartphone_Structure").GetComponent<Renderer>().bounds;
            var table=GameObject.Find("S04V_DiningTable_Structure").GetComponent<Renderer>().bounds;
            var book=GameObject.Find("S04V_Newspaper_Structure").GetComponent<Renderer>().bounds;
            review.Check("Telefon leży na półce, pełny obrys i kontakt powierzchni",Supported(phone,shelf));
            review.Check("Gazeta leży na blacie, pełny obrys i kontakt powierzchni",Supported(book,table));
            var keyNames=new[]{"SM_Hallway_Key_Blades_1","SM_Hallway_Key_Blades_2","SM_Hallway_Key_Bow_1","SM_Hallway_Key_Bow_2","SM_Hallway_Envelope"};
            review.Check("Telefon ma odstęp od kluczy i koperty",keyNames.All(n=>!phone.Intersects(GameObject.Find(n).GetComponent<Renderer>().bounds)));
            review.Check("6 unikalnych punktów wskaźników",game.stations.All(s=>s.markerPoint)&&game.stations.Select(s=>s.markerPoint).Distinct().Count()==6);
            var hall=new Vector3(-5.60f,1.63f,-2.62f);
            var fromOtherRoom=new Vector3(-3.31f,1.63f,-6.66f);
            var phoneMarker=At(Source.Phone).markerPoint.position;
            review.Check("Widoczność telefonu z holu",hud.CanSeeWorld(hall,phoneMarker));
            review.Check("Ściana zasłania telefon z gabinetu",!hud.CanSeeWorld(fromOtherRoom,phoneMarker));

            var cam=game.player.eye;
            cam.orthographic=false;
            Shot("CAM_Hall_Eye_Level");
            yield return review.Capture("HUD_Hol");
            MarkerShot();
            yield return new WaitForSecondsRealtime(.56f);
            yield return review.Capture("Wskazniki_Hol");
            Shot("CAM_Bedroom_Desk");
            yield return review.Capture("Polozenie_Krzeslo");
            Shot("CAM_Newspaper_Detail");
            yield return review.Capture("Polozenie_Gazeta");
            Shot("CAM_Phone_Detail");
            yield return review.Capture("Polozenie_Telefon");
        }

        void MarkerShot()
        {
            var cam=game.player.eye;
            var hall=new Vector3(-5.60f,1.63f,-2.62f);
            var target=At(Source.Phone).markerPoint.position;
            cam.orthographic=false;
            cam.transform.SetPositionAndRotation(hall,Quaternion.LookRotation(target-hall,Vector3.up));
            cam.fieldOfView=69;
        }

        static bool Supported(Bounds item,Bounds surface) =>
            item.min.x>=surface.min.x-.0001f&&item.max.x<=surface.max.x+.0001f&&
            item.min.z>=surface.min.z-.0001f&&item.max.z<=surface.max.z+.0001f&&
            Mathf.Abs(item.min.y-surface.max.y)<.003f;

        AYSStation At(Source source)=>game.stations.Single(s=>s.source==source);
        void Shot(string name)=>review.SetShot(name);

        void Approach(AYSStation station,float side=0)
        {
            var p=station.playerPoint.position+Vector3.up*.016f;
            var planar=Vector3.ProjectOnPlane(station.lookAt.position-p,Vector3.up).normalized;
            p+=Vector3.Cross(Vector3.up,planar)*side;
            game.player.PlaceForReview(p,station.lookAt.position-p-Vector3.up*game.player.eyeHeight);
        }

        IEnumerator Interact(Source src)
        {
            var station=At(src);
            var eye=game.player.eye;
            for(int side=-1;side<=1;side+=2)
            {
                Approach(station,side*.12f);
                bool open=game.TryStation(station);
                float roll=0;
                var previous=eye.transform.position;
                float dt=Time.unscaledTime;
                while(game.player.Busy&&Time.unscaledTime-dt<1.38f)
                {
                    yield return null;
                    roll=Mathf.Max(roll,Mathf.Abs(eye.transform.right.y));
                    previous=eye.transform.position;
                }
                float offset=Vector3.Distance(previous,station.cameraPoint.position);
                review.Check($"{src} podejście {side}: kamera pozioma, odchylenie {offset:F3} m",
                    open&&!game.player.Busy&&offset<.12f&&roll<.05f);
                if(!open)continue;
                if(side<0)
                {
                    game.ExitStation();
                    yield return new WaitForSecondsRealtime(.65f);
                    continue;
                }
                int channel=Choose(src);
                if(channel>=0)game.SelectChannel(channel);
                yield return null;
                if(src==Source.Phone)yield return PhoneViews();
                if(src==Source.Computer)yield return PcViews();
                if(src==Source.Newspaper)
                {
                    yield return review.Capture("Gazeta_Rozkladowka");
                    hud.SendMessage("SetNewspaperZoom",true);
                    yield return review.Capture("Gazeta_Artykul");
                    review.Check("Gazeta wraca do rozkładówki",hud.DeviceBack());
                }
                if(src==Source.Radio)
                {
                    yield return review.Capture("Radio_Skala");
                    var q=station.volumeKnob.localRotation;
                    station.SetVolume(.23f);
                    review.Check("Fizyczne pokrętło głośności zmienia kąt",Quaternion.Angle(q,station.volumeKnob.localRotation)>10);
                    station.SetVolume(game.audioRig.RadioVolume);
                    game.SetFrequency(87.5f);
                    yield return review.Capture("Radio_Szmer");
                    review.Check("Miedzy kanałami transkrypcja jest ukryta",game.Current==null);
                    game.SelectChannel(2);
                    review.Check("Dostrojenie przywraca treść",game.Tuned&&game.Current!=null);
                }
                if(src==Source.TV)
                {
                    int old=game.Channel;
                    yield return review.Capture("TV_Program");
                    for(int i=0;i<3;i++)
                    {
                        game.SelectChannel(i);
                        yield return review.Capture($"TV_Kanal_{i+1}");
                    }
                    game.SelectChannel(old);
                }
                if(src==Source.Window)yield return WindowViews();
                var story=game.Current;
                if(story!=null)
                {
                    int before=game.Round.evidence.Count;
                    game.SaveFragment(0);
                    var id=game.Round.EvidenceId(src,story,0);
                    review.Check("Neutralne potwierdzenie i zapis "+src,game.Round.evidence.Count==before+1&&
                        game.Round.evidence.Any(p=>p.id==id)&&game.LastEvidenceStored);
                    game.SaveFragment(0);
                    review.Check("Usunięcie zaznaczenia "+src,game.Round.evidence.Count==before&&!game.LastEvidenceStored);
                    game.SaveFragment(0);
                }
                game.ExitStation();
                yield return new WaitForSecondsRealtime(.66f);
                review.Check("Zakończenie interakcji "+src,!game.Station&&!game.player.Busy);
            }
        }

        int Choose(Source src)
        {
            string[] preferred=src switch
            {
                Source.TV=>new[]{"archive","viral","observatory"},Source.Window=>new[]{"observatory","flash","location"},
                Source.Computer=>new[]{"observatory","archive"},Source.Newspaper=>new[]{"archive","viral"},_=>new[]{"observatory","flash"}
            };
            foreach(var key in preferred)
                for(int i=0;i<3;i++)if(game.Round.Get(src,i).id==key)return i;
            if(src==Source.Window)
                for(int i=0;i<3;i++)
                    if(game.Round.Get(src,i).fragments.Length>1)return i;
            return -1;
        }

        IEnumerator PhoneViews()
        {
            game.SelectChannel(0);
            hud.PreviewPhonePage(0);
            yield return review.Capture("Telefon_Blokada");
            hud.PreviewPhonePage(1);
            yield return review.Capture("Telefon_Pulpit");
            hud.PreviewPhonePage(2);
            yield return review.Capture("Telefon_Powiadomienia");
            hud.PreviewPhonePage(3);
            yield return review.Capture("Telefon_SMS");
            game.SelectChannel(1);
            hud.PreviewPhonePage(4);
            yield return review.Capture("Telefon_Spolecznosc");
            hud.PreviewPhonePage(5);
            yield return review.Capture("Telefon_Profil");
            review.Check("Profil wraca do publikacji",hud.DeviceBack());
            hud.PreviewPhonePage(7);
            yield return review.Capture("Telefon_Komentarze");
            review.Check("Komentarze wracają do publikacji",hud.DeviceBack());
            game.SelectChannel(2);
            hud.PreviewPhonePage(6);
            yield return review.Capture("Telefon_Polaczenie");
        }

        IEnumerator PcViews()
        {
            int start=game.Channel;
            hud.PreviewPcPage(0);
            yield return review.Capture("PC_Pulpit");
            hud.PreviewPcPage(1);
            yield return review.Capture("PC_Przegladarka");
            int article=Enumerable.Range(0,3).Where(i=>game.Round.Get(Source.Computer,i).id=="archive").DefaultIfEmpty(start).First();
            game.SelectChannel(article);
            hud.PreviewPcPage(2);
            yield return review.Capture("PC_Artykul");
            int report=Enumerable.Range(0,3).Where(i=>game.Round.Get(Source.Computer,i).id=="observatory").DefaultIfEmpty(start).First();
            game.SelectChannel(report);
            hud.PreviewPcPage(3);
            yield return review.Capture("PC_Dokument");
            review.Check("Czytnik ma drogę powrotu do pulpitu",hud.DeviceBack());
        }

        IEnumerator WindowViews()
        {
            int before=game.Round.evidence.Count;
            var m=head(0);var k=head(1);
            Transform head(int index)=>hud.atmosphere.SpeakerHead(index);
            var eye=game.player.eye.transform.position;
            review.Check("Przez szybę widać obu rozmówców",m&&k&&hud.CanSeeWorld(eye,m.position)&&hud.CanSeeWorld(eye,k.position));
            yield return review.Capture("Okno_Marta");
            hud.AdvanceWindow(1);yield return null;
            review.Check("Następna wypowiedź zmienia rozmówcę bez zapisu",hud.WindowSpeaker==1&&game.Round.evidence.Count==before);
            yield return review.Capture("Okno_Kamil");
            hud.AdvanceWindow(-1);
            review.Check("Powrót do poprzedniego dymka",hud.WindowSpeaker==0);
        }

        IEnumerator CaptureArchive()
        {
            game.ToggleNotebook();
            yield return review.Capture("Materialy");
            var entry=game.Round.evidence.LastOrDefault();
            if(entry!=null)
            {
                game.RemoveEvidence(entry.id);
                review.Check("Możliwość usunięcia dowodu z materiałów",!game.Round.evidence.Any(p=>p.id==entry.id));
            }
            game.ToggleNotebook();
        }

        IEnumerator CaptureAnalysis()
        {
            var station=At(Source.Phone);
            Approach(station);
            bool opened=game.TryStation(station);
            yield return new WaitForSecondsRealtime(.72f);
            game.Advance(game.Round.Remaining+1);
            review.Check("Upływ czasu podczas telefonu kończy interakcję",opened&&!game.Station&&!game.Notebook&&
                game.Round.Phase==RoundPhase.Message&&!game.player.Busy);
            yield return review.Capture("Decyzja_SMS");
            game.Round.Answer(1);
            yield return review.Capture("Analiza");
            review.Check("Prawidłowa odpowiedź zachowuje informację o podstawie dowodowej",game.Round.Result!=null&&
                game.Round.Result.correct&&game.Round.Result.placement.Length==18&&game.Round.Result.evidence.Length==game.Round.evidence.Count);
        }

        IEnumerator EffectsAndSizes()
        {
            game.ResetRound(742,180);game.StartRound();
            if(!Application.isEditor)
            {
                foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1366,768),new Vector2Int(1920,1080),new Vector2Int(1457,817)})
                {
                    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                    yield return new WaitForSecondsRealtime(.66f);
                    review.Check($"Rozmiar interfejsu {size.x}×{size.y}",Screen.width==size.x&&Screen.height==size.y);
                    var phone=At(Source.Phone);Approach(phone);
                    if(game.TryStation(phone))
                    {
                        yield return new WaitForSecondsRealtime(.69f);
                        hud.PreviewPhonePage(1);
                        yield return review.Capture($"Rozmiar_{size.x}x{size.y}");
                        game.ExitStation();yield return new WaitForSecondsRealtime(.65f);
                    }
                }
                Screen.SetResolution(1600,900,FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(.63f);
            }
            AYSGraphics.Pixelation=true;
            AYSGraphics.VirtualHeight=360;
            AYSGraphics.Bypass=false;
            foreach(var station in game.stations)
            {
                Approach(station);
                bool open=game.TryStation(station);
                review.Check("Treść aktywna podczas testu filtrów "+station.source,open);
                if(!open)continue;
                yield return new WaitForSecondsRealtime(.73f);
                if(station.source==Source.Phone)hud.PreviewPhonePage(3);
                if(station.source==Source.Computer)hud.PreviewPcPage(2);
                AYSGraphics.Bypass=true;
                yield return review.Capture($"Filtr_{station.source}_0");
                AYSGraphics.Bypass=false;
                for(int i=1;i<=5;i++)yield return StrongFilter(station.source.ToString(),i);
                game.ExitStation();yield return new WaitForSecondsRealtime(.62f);
            }
            MarkerShot();
            yield return new WaitForSecondsRealtime(.48f);
            AYSGraphics.Bypass=true;
            yield return review.Capture("Filtr_Wskazniki_0");
            AYSGraphics.Bypass=false;
            for(int i=1;i<=5;i++)yield return StrongFilter("Wskazniki",i);
        }

        IEnumerator StrongFilter(string capture,int i)
        {
            var filter=(AYSFilter)i;
            AYSGraphics.Filter=filter;
            var p=AYSGraphics.Profile(filter);
            string original=JsonUtility.ToJson(p);
            try
            {
                p.intensity=1;p.contrast=1.5f;p.pattern=8;p.levels=2;
                p.quantization=1;p.monochrome=1;p.bayer=8;
                if(filter==AYSFilter.TwoTone)p.twoTone=true;
                if(filter==AYSFilter.Halftone) { p.dotSize=1.4f;p.sharpDots=true; }
                if(filter==AYSFilter.Shadows) { p.shadowWeight=1;p.midWeight=1;p.lightWeight=1; }
                yield return review.Capture($"Filtr_{capture}_{i}");
            }
            finally { JsonUtility.FromJsonOverwrite(original,p); }
        }
    }
}
