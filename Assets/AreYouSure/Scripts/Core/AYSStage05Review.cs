using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSStage05Review
    {
        readonly AYSReview review;
        readonly AYSGame game;
        readonly string filePath;

        internal AYSStage05Review(AYSReview review,string folder)
        {
            this.review=review;game=review.game;
            filePath=Path.Combine(folder,"Dzwiek_z_gry.wav");
        }

        internal IEnumerator Run()
        {
            var atmosphere=UnityEngine.Object.FindFirstObjectByType<AYSStage05Atmosphere>();
            var hud=UnityEngine.Object.FindFirstObjectByType<AYSHud>();
            var eye=game.player.eye;
            bool dither=game.style.worldDither;
            game.ResetRound(742,180);
            game.StartRound();
            game.HideGui=true;
            if(review.SetShot("CAM_Hall_Eye_Level"))
            {
                game.style.SetDither(false);
                yield return review.Capture("Dithering_Wylaczony");
                game.style.SetDither(true);
                yield return review.Capture("Dithering_Wlaczony");
            }
            game.style.SetDither(dither);
            if(review.SetShot("CAM_PC_Detail"))
            {
                var start=eye.transform.position;
                var sideways=eye.transform.right;
                var target=game.stations.First(s=>s.source==Source.Computer).lookAt.position;
                for(int frame=0;frame<9;frame++)
                {
                    var position=start+sideways*Mathf.Lerp(-.14f,.14f,frame/8f);
                    eye.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position,Vector3.up));
                    yield return review.Capture($"Materialy_w_ruchu_{frame:00}");
                }
            }
            if(review.SetShot("CAM_Bedroom_Bed"))yield return review.Capture("Sypialnia_Lozko");
            game.HideGui=false;
            var recorder=eye.gameObject.AddComponent<AYSReviewRecording>();
            recorder.Record();
            foreach(var station in game.stations)
            {
                var canonical=station.playerPoint.position+Vector3.up*.015f;
                var right=Vector3.Cross(Vector3.up,Vector3.ProjectOnPlane(station.lookAt.position-canonical,Vector3.up)).normalized;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    var p=canonical+right*(.13f*sign);
                    var look=station.lookAt.position-p+right*.13f*sign;
                    game.player.PlaceForReview(p,look);
                    bool began=game.TryStation(station);
                    float roll=0,jump=0;
                    var previous=eye.transform.rotation;
                    var startTime=Time.realtimeSinceStartup;
                    while(game.player.Busy && Time.realtimeSinceStartup<startTime+1.35f)
                    {
                        yield return null;
                        roll=Mathf.Max(roll,Mathf.Abs(eye.transform.right.y));
                        jump=Mathf.Max(jump,Quaternion.Angle(previous,eye.transform.rotation));
                        previous=eye.transform.rotation;
                    }
                    float endpoint=Vector3.Distance(eye.transform.position,station.cameraPoint.position);
                    review.Check($"Najkrótszy obrót kamery {station.source} z {(sign<0?"lewej":"prawej")} · odchylenie {endpoint:F2} m",
                        began && !game.player.Busy && roll<.055f && jump<29 && endpoint<.24f);
                    if(game.Station && sign>0 && station.source==Source.Radio)
                        yield return CheckRadio(station);
                    if(game.Station && sign>0 && station.source==Source.Window)
                        yield return CheckWindow(hud,atmosphere);
                    if(game.Station)game.ExitStation();
                    yield return new WaitForSecondsRealtime(.48f);
                    review.Check("Powrót kamery Stage 05 "+station.source+" "+sign,!game.player.Busy &&
                        Vector3.Distance(eye.transform.position,p+Vector3.up*game.player.eyeHeight)<.21f);
                }
            }

            var rotor=atmosphere.fanRotor;
            var origin=rotor.position;
            var rotation=rotor.localRotation;
            yield return new WaitForSecondsRealtime(.27f);
            review.Check("Łopatki obracają się wokół stałego wału",Quaternion.Angle(rotation,rotor.localRotation)>10 &&
                Vector3.Distance(origin,rotor.position)<.001f);
            var fanSource=rotor.GetComponentInChildren<AudioSource>();
            review.Check("Przestrzenna pętla wentylatora w grupie Ambience",fanSource && fanSource.loop &&
                fanSource.spatialBlend>.99f && fanSource.outputAudioMixerGroup && fanSource.outputAudioMixerGroup.name=="Ambience");
            review.Check("Kanały miksera",atmosphere.audioRig.ambienceBus && atmosphere.audioRig.footstepsBus &&
                atmosphere.audioRig.devicesBus && atmosphere.audioRig.uiBus && atmosphere.audioRig.dialogueBus && atmosphere.audioRig.exteriorBus);
            game.HideGui=true;
            Vector3 fanView=origin+new Vector3(.38f,.26f,.49f);
            eye.transform.SetPositionAndRotation(fanView,Quaternion.LookRotation(origin-fanView,Vector3.up));
            eye.fieldOfView=37;
            yield return review.Capture("Wentylator_w_pokoju");
            game.HideGui=false;
            game.player.PlaceForReview(origin+new Vector3(.25f,-1.47f,.29f),rotor.position-(origin+new Vector3(.25f,-1.47f,.29f)));
            yield return new WaitForSecondsRealtime(1.0f);
            atmosphere.audioRig.Step(false);
            yield return new WaitForSecondsRealtime(.38f);
            atmosphere.audioRig.Step(true);
            yield return new WaitForSecondsRealtime(.38f);
            atmosphere.audioRig.Door(eye.transform.position+Vector3.forward,false);
            yield return new WaitForSecondsRealtime(.6f);
            atmosphere.audioRig.Sms();
            yield return new WaitForSecondsRealtime(.43f);
            review.Check("Nagranie rzeczywistego wyjścia audio",recorder.WriteWave(filePath)>1000);
            UnityEngine.Object.Destroy(recorder);
        }

        IEnumerator CheckRadio(AYSStation station)
        {
            var axis=station.tuningKnob;
            var pivot=axis.position;
            var normal=axis.forward;
            var renderer=axis.GetComponentInChildren<MeshRenderer>();
            Vector3 previous=station.frequencyPointer.position;
            bool steady=true,advanced=false,reversed=false;
            foreach(float frequency in new[]{87.5f,94.2f,103.6f,108f,94.2f,87.5f})
            {
                game.SetFrequency(frequency);
                yield return new WaitForSecondsRealtime(.26f);
                Vector3 travel=station.frequencyPointer.position-previous;
                float movement=Vector3.Dot(travel,station.frequencyPointer.parent.TransformDirection(station.pointerTravelAxis));
                if(frequency==103.6f)advanced=movement>.008f;
                if(frequency==94.2f && advanced)reversed=movement<-.008f;
                previous=station.frequencyPointer.position;
                steady&=Vector3.Distance(pivot,axis.position)<.001f && Vector3.Dot(normal,axis.forward)>.999f &&
                    Vector3.Cross(renderer.bounds.center-pivot,normal).magnitude<.007f;
                if(frequency==108f)yield return review.Capture("Radio_Wysoka_czestotliwosc");
            }
            review.Check("Pokrętło trzyma oś, a wskazówka zmienia kierunek w zakresie 87,5–108 MHz",steady&&advanced&&reversed);
            yield return review.Capture("Radio_Niska_czestotliwosc");
        }

        IEnumerator CheckWindow(AYSHud hud,AYSStage05Atmosphere atmosphere)
        {
            game.SelectChannel(0);
            yield return null;
            yield return review.Capture("Dymek_Marta");
            var evidence=game.Round.evidence.Count;
            var rot=atmosphere.kamil.rightElbow.localRotation;
            int current=hud.WindowLine;
            hud.AdvanceWindow(1);
            yield return new WaitForSecondsRealtime(.67f);
            review.Check("Następny dymek zmienia rozmówcę bez automatycznego dowodu",
                hud.WindowLine==current+1 && hud.WindowSpeaker==1 && game.Round.evidence.Count==evidence);
            review.Check("Reakcja ręki mówiącego NPC",Quaternion.Angle(rot,atmosphere.kamil.rightElbow.localRotation)>2);
            yield return review.Capture("Dymek_Kamil");
            game.SaveFragment(hud.WindowLine);
            review.Check("Wypowiedź z dymka zapisuje się po świadomym wyborze",game.Round.evidence.Count==evidence+1);
            hud.AdvanceWindow(-1);
            review.Check("Powrót do poprzedniego dymka",hud.WindowLine==current);
        }
    }

    sealed class AYSReviewRecording : MonoBehaviour
    {
        const int OutputRate=16000;
        readonly List<short> pcm=new();
        int sourceRate, accumulator;
        bool capturing;

        internal void Record()
        {
            sourceRate=AudioSettings.outputSampleRate;
            lock(pcm)capturing=true;
        }

        void OnAudioFilterRead(float[] data,int channels)
        {
            lock(pcm)
            {
                if(!capturing || channels<1)return;
                for(int i=0;i<data.Length;i+=channels)
                {
                    accumulator+=OutputRate;
                    if(accumulator<sourceRate)continue;
                    accumulator-=sourceRate;
                    float sum=0;
                    for(int j=0;j<channels;j++)sum+=data[i+j];
                    float mixed=Math.Clamp(sum/channels,-1,1);
                    pcm.Add((short)(mixed*32760));
                }
            }
        }

        internal int WriteWave(string path)
        {
            lock(pcm)
            {
                capturing=false;
                using var result=new BinaryWriter(File.Create(path),Encoding.ASCII);
                void Tag(string s)=>result.Write(Encoding.ASCII.GetBytes(s));
                int bytes=pcm.Count*sizeof(short);
                Tag("RIFF");result.Write(bytes+36);Tag("WAVE");Tag("fmt ");result.Write(16);result.Write((short)1);
                result.Write((short)1);result.Write(OutputRate);result.Write(OutputRate*2);result.Write((short)2);
                result.Write((short)16);Tag("data");result.Write(bytes);
                foreach(short value in pcm)result.Write(value);
                return pcm.Count;
            }
        }
    }
}
