using System;
using System.Linq;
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
        public bool Notebook { get; private set; }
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
        AYSStation phone,behindPhone;
        public AYSTelevision television { get; private set; }
        int behindChannel;
        public string LastEvidenceAction { get; private set; }
        public bool LastEvidenceStored { get; private set; }
        public bool LastEvidencePhoto { get; private set; }
        public float LastEvidenceAt { get; private set; }

        void Awake()
        {
            hud=FindFirstObjectByType<AYSHud>();
            phone=Array.Find(stations,s=>s && s.source==Source.Phone);
            HidePhoneModel();
            var tv=Array.Find(stations,s=>s && s.source==Source.TV);
            if(tv)
            {
                television=gameObject.AddComponent<AYSTelevision>();
                television.Init(this,tv);
            }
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
            Station=null; Notebook=Paused=false; Channel=0; LastEvidenceAction=null;
            lastChannel=new int[6];
            Round=new ScenarioRound(database,seed);
            if(hud)hud.ResetPcPageTimes();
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
                if(hud)hud.LogPcPageTimes();
                if(AYSDisplaySettings.Instance && AYSDisplaySettings.Instance.Pending)AYSDisplaySettings.Instance.Revert();
                else if(Paused)
                {
                    if(!hud || !hud.CloseAccess())SetPause(false);
                }
                else if(Notebook)ToggleNotebook();
                else if(Station && (Station.source!=Source.Computer || !hud || !hud.PcBrowserVisible))
                {
                    if(!hud || !hud.DeviceBack())ExitStation();
                }
                else SetPause(true);
            }
            if(k.tabKey.wasPressedThisFrame && !Paused)ToggleNotebook();
            if(k.qKey.wasPressedThisFrame && !Paused && !Notebook && !player.Busy)
            {
                if(PhoneOpen)ExitStation();
                else OpenPhone();
            }
            // E puts down the device in use; it does nothing while the phone is up or text is being typed.
            if(k.eKey.wasPressedThisFrame && !Notebook && !Paused && Station && !PhoneOpen && !player.Busy &&
               GUIUtility.keyboardControl==0)ExitStation();
            else if(k.eKey.wasPressedThisFrame && !Notebook && !Paused && !Station && !player.Busy)
            {
                if(player.HoveredDoor)player.HoveredDoor.Toggle();
                else TryStation(player.Hovered);
            }
            if(Station && !Notebook && !Paused && Station.source==Source.Radio && Mouse.current!=null)
            {
                float scroll=Mouse.current.scroll.ReadValue().y;
                if(Mathf.Abs(scroll)>.1f)SetFrequency(Frequency+Mathf.Sign(scroll)*.2f);
            }
            if(Station && !Notebook && !Paused && !player.Busy)
            {
                if(k.leftArrowKey.wasPressedThisFrame)ChangeStationBy(-1);
                if(k.rightArrowKey.wasPressedThisFrame)ChangeStationBy(1);
            }
        }

        void LateUpdate()
        {
            if(hud)hud.UpdatePcPageTiming();
        }

        public void ChangeStationBy(int delta)
        {
            if(!Station)return;
            if(Station.source==Source.Radio)SetFrequency(Frequency+delta*.2f);
            else if(Station.source==Source.Newspaper)SelectChannel(Mathf.Clamp(Channel+delta,0,2));
            else
            {
                int count=ChannelCount(Station.source);
                SelectChannel((Channel+count+delta)%count);
            }
        }

        // The TV has one channel per film; every other device has three.
        public int ChannelCount(Source source) =>
            source==Source.TV && television && television.ChannelCount>0 ? television.ChannelCount : 3;
        public int LastChannel(Source source) => lastChannel[(int)source];

        void UpdateInputMode()
        {
            if(!player)return;
            var walking=!Station && !Notebook && !Paused && !Reviewing;
            player.controls=walking;
            Cursor.lockState=walking?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!walking;
        }

        public void SetPause(bool value)
        {
            if(Paused!=value)GUIUtility.hotControl=0;
            Paused=value;
            UpdateInputMode();
        }
        public void ToggleNotebook() { Notebook=!Notebook; UpdateInputMode(); }
        public bool PhoneOpen => Station && Station==phone;
        // The device the player was using when the phone was raised; it is resumed when the phone is put away.
        public AYSStation BehindPhone => PhoneOpen ? behindPhone : null;

        // Runs draw as if the device behind the phone were the one in use, then puts the phone back.
        internal void AsBehindPhone(Action draw)
        {
            if(!BehindPhone)return;
            var station=Station;
            int channel=Channel;
            Station=behindPhone;Channel=behindChannel;
            try { draw(); }
            finally { Station=station;Channel=channel; }
        }

        // The phone is carried by the player: Q raises it without moving the camera.
        // It takes priority over a device in use, which is only paused, not left.
        public bool OpenPhone()
        {
            if(!phone || PhoneOpen || Notebook || Paused) return false;
            behindPhone=Station;
            behindChannel=Channel;
            Station=phone;
            SelectChannel(lastChannel[(int)Source.Phone]);
            UpdateInputMode();
            return true;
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
            if(!target || target==phone || Station || Notebook || Paused || !player.BeginStation(target))return false;
            Station=target;
            SelectChannel(lastChannel[(int)Station.source]);
            UpdateInputMode();
            return true;
        }
        public void ExitStation()
        {
            if(!Station)return;
            audioRig.UiTick(.56f);
            GUIUtility.hotControl=0;
            if(PhoneOpen)
            {
                Station=behindPhone;
                behindPhone=null;
                if(Station)Channel=behindChannel;
                UpdateInputMode();
                return;
            }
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
            Channel=Mathf.Clamp(channel,0,ChannelCount(Station.source)-1);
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
            var story=Current;
            if(!Station || story==null || fragment<0 || fragment>=story.fragments.Length)return;
            var source=Station.source;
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
