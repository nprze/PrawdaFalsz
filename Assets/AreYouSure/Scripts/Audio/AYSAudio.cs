using System;
using UnityEngine;
using UnityEngine.Audio;

namespace AreYouSure
{
    public sealed class AYSAudio : MonoBehaviour
    {
        public Transform computer,television,radio,deskFan;
        public AudioMixerGroup ambienceBus,footstepsBus,devicesBus,uiBus,dialogueBus,exteriorBus;
        public Vector3 street=new(-4.2f,1.15f,3.55f);
        AudioSource close,foot,pc,crt,dial,program,window,hinge,fan,conversation;
        AudioClip wood,tile,click,paper,sms,staticClip,shift,clack,creak,traffic,towerPoint,towerLevel;
        float lastStatic;
        public float RadioVolume { get; private set; }=.7f;
        float nextCar,nextCreak;
        const int Rate=22050;

        void Awake()
        {
            close=MakeSource("Interfejs i papier",null,0,1.4f,uiBus);
            foot=MakeSource("Kroki",null,0,1.4f,footstepsBus);
            hinge=MakeSource("Skrzydła drzwi",null,.94f,4.8f,devicesBus);
            pc=MakeSource("Wentylator komputera",computer,.98f,2.7f,devicesBus);
            crt=MakeSource("Szum kineskopu",television,.98f,2.4f,devicesBus);
            dial=MakeSource("Głośnik radia",radio,.96f,3.8f,devicesBus);
            program=MakeSource("Program radia",radio,.96f,3.8f,devicesBus);program.loop=true;
            window=MakeSource("Ulica i wiatr",null,1,12,exteriorBus);window.transform.position=street;
            conversation=MakeSource("Szum otoczenia rozmówców",null,1,6,dialogueBus);conversation.transform.position=street;
            wood=Clip("Krok na deskach",.23f,(t,n)=>(Osc(t,79)*.34f+Osc(t,119)*.14f+n*.52f)*Mathf.Exp(-t*23)*Envelope(t,.23f)*.25f,1400);
            tile=Clip("Krok na ceramice",.19f,(t,n)=>(Osc(t,145)*.13f+Osc(t,260)*.13f+n*.64f)*Mathf.Exp(-t*25)*Envelope(t,.19f)*.22f,2200);
            click=Clip("Przełącznik",.085f,(t,n)=>(n*.72f+Osc(t,280)*.19f)*Mathf.Exp(-t*56)*Envelope(t,.085f)*.16f,2000);
            towerPoint=Clip("Tower Stack – punkt",.14f,(t,_)=>
                (Osc(t,523)*.72f+Osc(t,1046)*.18f)*Mathf.Exp(-t*25)*Envelope(t,.14f)*.22f,100);
            towerLevel=Clip("Tower Stack – poziom",.30f,(t,_)=>
                (Osc(t,523)*Envelope(t,.16f)*Mathf.Exp(-t*15)+
                 Osc(t-.09f,784)*Envelope(t-.09f,.21f)*Mathf.Exp(-(t-.09f)*14))*.21f,100);
            paper=Clip("Przewrócenie papieru",.30f,(t,n)=>Mathf.Sin(Mathf.PI*t/.30f)*n*.082f,2100);
            RadioVolume=Mathf.Clamp01(PlayerPrefs.GetFloat("AYS07.radio",.7f));
            sms=Clip("Wiadomość",.35f,(t,n)=>(Osc(t,480)*.8f+Osc(t,720)*.16f)*Mathf.Exp(-t*11)*Envelope(t,.35f)*.10f,1400);
            staticClip=Clip("Przytłumiony szmer radia",2,(t,n)=>(n*.84f+Osc(t,55)*.10f)*(.83f+.17f*Osc(t,1.5f))*.069f,1400);
            shift=Clip("Przełączenie CRT",.14f,(t,n)=>(Osc(t,102)*.20f+n*.54f)*Mathf.Exp(-t*30)*Envelope(t,.14f)*.16f,1700);
            clack=Clip("Zapadka drzwi",.14f,(t,n)=>(Osc(t,105)*.42f+n*.44f)*Mathf.Exp(-t*33)*Envelope(t,.14f)*.27f,1600);
            creak=Clip("Zawias i drewno",.60f,(t,n)=>(Mathf.Sin(1610*t+2.1f*Mathf.Sin(9*t))*.24f+Osc(t,72)*.43f+n*.19f)
                * Mathf.Pow(Mathf.Sin(Mathf.PI*t/.60f),1.9f)*.067f,750);
            traffic=Clip("Samochód za oknem",5.8f,(t,n)=>(Osc(t,68-t*1.6f)*.47f+n*.33f)
                *Mathf.Pow(Mathf.Sin(Mathf.PI*t/5.8f),3f)*.19f,240);
            Loop(pc,Clip("Chłodzenie komputera",3,(t,n)=>(Osc(t,50)*.29f+Osc(t,97)*.10f+n*.51f)*.033f,440),.33f);
            Loop(crt,Clip("Zasilacz kineskopu",2,(t,n)=>(Osc(t,100)*.29f+Osc(t,150)*.11f+n*.12f)*.022f,440),.25f);
            Loop(window,Clip("Wiatr przy ulicy",7,(t,n)=>(Osc(t,29)*.18f+Osc(t,41)*.08f+n*.60f)*(.62f+.21f*Osc(t,1/7f))*.051f,190),.30f);
            Loop(conversation,Clip("Powietrze na chodniku",4,(t,n)=>n*(.5f+.18f*Osc(t,.75f))*.010f,420),.18f);
            if(deskFan)
            {
                fan=MakeSource("Wentylator stołowy",deskFan,1,2.9f,ambienceBus);
                fan.minDistance=.27f;
                Loop(fan,Clip("Silnik i strumień powietrza",4,(t,n)=>(Osc(t,24)*.22f+Osc(t,48)*.09f+n*.59f)
                    *(.78f+.16f*Osc(t,4f))*.031f,610),.28f);
            }
            // The recorded noise replaces the generated one when the sound library has it.
            dial.clip=Sounds&&Sounds.radioNoise?Sounds.radioNoise:staticClip;dial.loop=true;
            nextCar=Time.unscaledTime+8.8f;
        }

        void Update()
        {
            if(Time.unscaledTime<nextCar)return;
            window.PlayOneShot(traffic,.36f);
            nextCar=Time.unscaledTime+UnityEngine.Random.Range(23f,43f);
        }

        static float Osc(float t,float hz)=>Mathf.Sin(2*Mathf.PI*t*hz);
        static float Envelope(float t,float length)=>Mathf.Clamp01(t/.005f)*Mathf.Clamp01((length-t)/.018f);

        AudioSource MakeSource(string title,Transform location,float spatial,float distance,AudioMixerGroup bus)
        {
            var go=new GameObject(title);
            go.transform.SetParent(location?location:transform,false);
            var result=go.AddComponent<AudioSource>();
            result.playOnAwake=false;result.spatialBlend=spatial;result.dopplerLevel=0;
            result.rolloffMode=AudioRolloffMode.Linear;result.minDistance=.5f;result.maxDistance=distance;
            result.outputAudioMixerGroup=bus;
            return result;
        }

        static void Loop(AudioSource source,AudioClip clip,float volume)
        {
            source.clip=clip;source.loop=true;source.volume=volume;source.Play();
        }

        static AudioClip Clip(string name,float length,Func<float,float,float> value,int noiseRate)
        {
            int count=(int)(Rate*length);
            var samples=new float[count];var r=new System.Random(1717);
            var noise=new float[Mathf.Max(2,Mathf.RoundToInt(noiseRate*length))];
            for(int i=0;i<noise.Length;i++)noise[i]=(float)(r.NextDouble()*2-1);
            for(int i=0;i<count;i++)
            {
                float index=i/(float)count*noise.Length;
                int left=Mathf.Min((int)index,noise.Length-1);
                float n=Mathf.SmoothStep(noise[left],noise[(left+1)%noise.Length],index-left);
                samples[i]=value(i/(float)Rate,n);
            }
            var result=AudioClip.Create(name,count,1,Rate,false);result.SetData(samples,0);
            return result;
        }

        public void Step(bool hard)
        {
            if(!foot)return;
            foot.pitch=UnityEngine.Random.Range(.94f,1.06f);
            foot.PlayOneShot(hard?tile:wood,.48f);
            if(!hard && Time.unscaledTime>nextCreak && UnityEngine.Random.value<.12f)
            {
                nextCreak=Time.unscaledTime+5;
                foot.PlayOneShot(creak,.23f);
            }
        }

        public void UI(Source source)
        {
            if(!close)return;
            float scale=AYSHud.InterfaceVolume;
            switch(source)
            {
                case Source.TV: crt.PlayOneShot(shift,.25f*scale);break;
                case Source.Radio: close.PlayOneShot(click,.19f*scale);break;
                case Source.Computer: pc.PlayOneShot(click,.25f*scale);break;
                case Source.Newspaper: close.PlayOneShot(paper,.31f*scale);break;
                default: UiTick();break;
            }
        }

        public void Door(Vector3 position,bool latch)
        {
            if(!hinge)return;
            hinge.transform.position=position;
            hinge.PlayOneShot(clack,latch?.52f:.27f);
            if(!latch)hinge.PlayOneShot(creak,.44f);
        }

        public void UiTick(float strength=1)
        {
            if(close)close.PlayOneShot(click,.22f*Mathf.Clamp01(strength)*AYSHud.InterfaceVolume);
        }

        internal void TowerPoint(bool levelUp)
        {
            if(close)close.PlayOneShot(levelUp?towerLevel:towerPoint,.63f*AYSHud.InterfaceVolume);
        }

        public void Sms(){if(close)close.PlayOneShot(sms,.55f*AYSHud.InterfaceVolume);}

        AYSSoundLibrary sounds;
        public AYSSoundLibrary Sounds=>sounds?sounds:sounds=Resources.Load<AYSSoundLibrary>("Audio/SoundLibrary");
        public void Notification()
        {
            var sounds=Sounds;
            if(close && sounds && sounds.notification)close.PlayOneShot(sounds.notification,sounds.notificationVolume*AYSHud.InterfaceVolume);
        }

        public void SetRadioVolume(float strength)
        {
            RadioVolume=Mathf.Clamp01(strength);
            PlayerPrefs.SetFloat("AYS07.radio",RadioVolume);
            if(dial)dial.volume=lastStatic*NoiseLevel*RadioVolume;
            if(program)program.volume=StationLevel*RadioVolume;
        }

        float NoiseLevel=>dial&&Sounds&&dial.clip==Sounds.radioNoise?Sounds.radioNoiseVolume:.22f;
        float StationLevel=>Sounds?Sounds.stationVolume:.8f;

        // What the tuned station plays; at is where the broadcast is now, so tuning in joins it midway, like a live station.
        public void RadioProgram(AudioClip clip,float at,bool paused)
        {
            if(!program)return;
            if(!clip)
            {
                if(program.clip){program.Stop();program.clip=null;}
                return;
            }
            program.volume=StationLevel*RadioVolume;
            at=Mathf.Repeat(at,clip.length);
            if(program.clip!=clip)
            {
                program.clip=clip;
                program.time=at;
                program.Play();
            }
            if(paused)
            {
                if(program.isPlaying)program.Pause();
                return;
            }
            if(!program.isPlaying)
            {
                program.time=at;
                program.UnPause();
                if(!program.isPlaying)program.Play();
            }
            else if(Mathf.Abs(program.time-at)>1.5f)program.time=at;
        }

        public void Tune(float offStation)
        {
            if(!dial)return;
            lastStatic=Mathf.Clamp01(offStation);
            dial.volume=lastStatic*NoiseLevel*RadioVolume;
            if(offStation>.01f && !dial.isPlaying)dial.Play();
            if(offStation<=.01f && dial.isPlaying)dial.Stop();
        }

        public void SetFocus(bool active,float dt)
        {
            if(window)window.volume=Mathf.MoveTowards(window.volume,active?.13f:.30f,dt*.39f);
            if(fan)fan.volume=Mathf.MoveTowards(fan.volume,active?.14f:.28f,dt*.38f);
        }
    }
}
