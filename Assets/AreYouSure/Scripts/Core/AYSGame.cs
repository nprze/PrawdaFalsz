using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    public sealed class AYSGame : MonoBehaviour
    {
        public TextAsset scenario;
        public Texture2D quarry;
        public AYSPlayer player;
        public AYSStyle style;
        public AYSAudio audioRig;
        public AYSStation[] stations;
        public Transform spawn;
        public int configuredSeed;
        public AYSSocialFeed CurrentFeed;
        public ScenarioRound Round { get; private set; }
        public AYSStation Station { get; private set; }
        public bool Paused { get; private set; }
        public int Channel { get; private set; }
        public float Frequency { get; private set; }
        public float SwitchFx { get; private set; }
        public bool Reviewing { get; set; }
        public bool HideGui { get; set; }
        public static readonly float[] Frequencies={88.4f,94.2f,103.6f};
        ScenarioData database;
        int[] lastChannel;
        AYSHud hud;
        AYSStation phone;
        public bool PhoneOpen { get; private set; }
        internal int PhoneChannel => lastChannel[(int)Source.Phone];
        internal Story PhoneStory => Round.Get(Source.Phone,PhoneChannel);
        public string LastEvidenceAction { get; private set; }
        public bool LastEvidenceStored { get; private set; }
        public bool LastEvidencePhoto { get; private set; }
        public float LastEvidenceAt { get; private set; }

        void Awake()
        {
            hud=FindFirstObjectByType<AYSHud>();
            phone=Array.Find(stations,s=>s && s.source==Source.Phone);
            HidePhoneModel();
            database=JsonUtility.FromJson<ScenarioData>(scenario.text);
            int seed=ReadNumber("--ays-seed",configuredSeed);
            ResetRound(seed==0?Environment.TickCount:seed);
        }

        static int ReadNumber(string key,int def)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0 && i+1<args.Length && int.TryParse(args[i+1],out var n)?n:def;
        }

        public void ResetRound(int seed)
        {
            Station=null; PhoneOpen=false; Paused=false; Channel=0; LastEvidenceAction=null;
            lastChannel=new int[6];
            Round=new ScenarioRound(database,seed);
            if(hud)
            {
                hud.ResetPcPageTimes();
                hud.ResetMediaExposure();
                hud.ResetPhoneView();
            }
            if(spawn && player)player.PlaceForReview(spawn.position,spawn.forward);
            UpdateInputMode();
        }

        void Update()
        {
            if(Round==null) return;
            SwitchFx=Mathf.MoveTowards(SwitchFx,0,Time.unscaledDeltaTime);
            if(Reviewing) return;
            var k=Keyboard.current;
            if(k==null) return;
            if(k.escapeKey.wasPressedThisFrame)
            {
                if(hud)
                {
                    hud.LogPcPageTimes();
                    hud.LogMediaExposure();
                }
                if(AYSDisplaySettings.Instance && AYSDisplaySettings.Instance.Pending)AYSDisplaySettings.Instance.Revert();
                else if(Paused)
                {
                    if(!hud || !hud.CloseAccess())SetPause(false);
                }
                else if(Station && Station.source==Source.Computer && hud && hud.PcBrowserVisible)
                    SetPause(true);
                else if(PhoneOpen)
                {
                    if(!hud || !hud.PhoneBack())ClosePhone();
                }
                else if(Station)
                {
                    if(!hud || !hud.DeviceBack())ExitStation();
                }
                else SetPause(true);
            }
            if(k.qKey.wasPressedThisFrame && !Paused && !player.Busy)
            {
                if(PhoneOpen)ClosePhone();
                else OpenPhone();
            }
            if(k.eKey.wasPressedThisFrame && !Paused && !player.Busy && GUIUtility.keyboardControl==0)
            {
                if(Station)ExitStation();
                else if(PhoneOpen)TryStation(player.StationInView());
                else if(player.HoveredDoor)player.HoveredDoor.Toggle();
                else TryStation(player.Hovered);
            }
            if(Station && !Paused && Station.source==Source.Radio && Mouse.current!=null &&
               (!PhoneOpen || !hud || !hud.PhoneCoversPointer()))
            {
                float scroll=Mouse.current.scroll.ReadValue().y;
                if(Mathf.Abs(scroll)>.1f)SetFrequency(Frequency+Mathf.Sign(scroll)*.2f);
            }
            if(Station && !Paused && !player.Busy && (!PhoneOpen || !hud || !hud.PhoneCoversPointer()) &&
               GUIUtility.keyboardControl==0)
            {
                if(k.leftArrowKey.wasPressedThisFrame)ChangeStationBy(-1);
                if(k.rightArrowKey.wasPressedThisFrame)ChangeStationBy(1);
            }
        }

        void LateUpdate()
        {
            if(!hud)return;
            hud.UpdatePcPageTiming();
            hud.UpdatePhoneGame();
        }

        public void ChangeStationBy(int delta)
        {
            if(!Station)return;
            if(Station.source==Source.Radio)SetFrequency(Frequency+delta*.2f);
            else if(Station.source==Source.Newspaper)SelectChannel(Mathf.Clamp(Channel+delta,0,2));
            else SelectChannel((Channel+3+delta)%3);
        }

        void UpdateInputMode()
        {
            if(!player)return;
            var walking=!Station && !PhoneOpen && !Paused && !Reviewing;
            player.controls=walking;
            Cursor.lockState=walking?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!walking;
        }

        public void SetPause(bool value)
        {
            if(Paused!=value)GUIUtility.hotControl=0;
            if(value && hud)hud.StopMediaExposure();
            Paused=value;
            UpdateInputMode();
        }
        public bool OpenPhone()
        {
            if(!phone || PhoneOpen || Paused)return false;
            if(hud)hud.StopMediaExposure();
            GUIUtility.hotControl=0;
            GUIUtility.keyboardControl=0;
            PhoneOpen=true;
            audioRig?.UI(Source.Phone);
            UpdateInputMode();
            return true;
        }

        public void ClosePhone()
        {
            if(!PhoneOpen)return;
            if(hud)hud.StopMediaExposure();
            GUIUtility.hotControl=0;
            PhoneOpen=false;
            if(hud)hud.ReturnPhoneToLock();
            audioRig?.UiTick(.56f);
            UpdateInputMode();
        }

        internal void SelectPhoneChannel(int channel)
        {
            lastChannel[(int)Source.Phone]=channel;
            Round.Note(Source.Phone,PhoneStory);
            audioRig?.UI(Source.Phone);
        }

        // The phone no longer lies in the room, so its model and interaction trigger are switched off.
        void HidePhoneModel()
        {
            if(!phone)return;
            foreach(var trigger in phone.GetComponentsInChildren<Collider>(true))trigger.enabled=false;
            foreach(var name in new[]{"S04G_Smartphone","INT_Phone_01","Phone_Screen"})
            {
                var model=GameObject.Find(name);
                if(model)model.SetActive(false);
            }
        }

        public bool TryStation(AYSStation target)
        {
            if(!target || target==phone || Station || Paused || !player.BeginStation(target))return false;
            Station=target;
            SelectChannel(lastChannel[(int)Station.source]);
            UpdateInputMode();
            return true;
        }
        public void ExitStation()
        {
            if(!Station)return;
            if(hud)hud.StopMediaExposure();
            audioRig.UiTick(.56f);
            GUIUtility.hotControl=0;
            GUIUtility.keyboardControl=0;
            audioRig.Tune(0);
            Station=null;
            player.Return();
            UpdateInputMode();
        }
        public bool Tuned => Station && (Station.source!=Source.Radio || Mathf.Abs(Frequency-Frequencies[Channel])<=.29f);
        public Story Current => Station && Tuned ? Round.Get(Station.source,Channel) : null;
        public void SelectChannel(int channel)
        {
            if(!Station)return;
            Channel=Mathf.Clamp(channel,0,2);
            lastChannel[(int)Station.source]=Channel;
            if(Station.source==Source.Radio)
            {
                Frequency=Frequencies[Channel];Station.Tune(Frequency);audioRig.Tune(0);
            }
            Round.Note(Station.source,Round.Get(Station.source,Channel));
            Station.Present(Round.Get(Station.source,Channel),quarry,Channel);
            SwitchFx=.16f;
            audioRig.UI(Station.source);
        }
        public void SetFrequency(float frequency)
        {
            if(!Station || Station.source!=Source.Radio)return;
            Frequency=Mathf.Clamp(Mathf.Round(frequency*10)/10f,87.5f,108);
            int nearest=0;
            for(int i=1;i<3;i++) if(Mathf.Abs(Frequencies[i]-Frequency)<Mathf.Abs(Frequencies[nearest]-Frequency)) nearest=i;
            Channel=nearest;
            Station.Tune(Frequency);
            audioRig.Tune(Tuned?0:.65f);
            if(Tuned) Round.Note(Station.source,Round.Get(Station.source,Channel));
        }
        public void SaveFragment(int fragment)
        {
            if(Station)SaveFragment(fragment,Station.source,Current);
        }

        internal void SaveFragment(int fragment,Source source,Story story)
        {
            if(story==null || fragment<0 || fragment>=story.fragments.Length)return;
            bool had=Round.Contains(source,story,fragment);
            Round.Toggle(source,story,fragment);
            bool stored=Round.Contains(source,story,fragment);
            if(had!=stored)AnnounceEvidence(stored,story.fragments[fragment].Visual);
        }

        public void RemoveEvidence(string id)
        {
            int before=Round.evidence.Count;
            Round.Remove(id);
            if(Round.evidence.Count!=before)AnnounceEvidence(false,false);
        }

        void AnnounceEvidence(bool stored,bool photo)
        {
            LastEvidenceAt=Time.unscaledTime;
            LastEvidenceStored=stored;
            LastEvidencePhoto=photo;
            LastEvidenceAction=stored?(photo?"Zapisano kadr":"Zapisano fragment"):"Usunięto z materiałów";
            audioRig.Evidence(stored,photo);
        }
    }
}
