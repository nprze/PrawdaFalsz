using System;
using System.IO;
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
        public int configuredSeed, timerSeconds=180;
        public ScenarioRound Round { get; private set; }
        public AYSStation Station { get; private set; }
        public bool Notebook { get; private set; }
        public bool Paused { get; private set; }
        public int Channel { get; private set; }
        public float Frequency { get; private set; }
        public float SwitchFx { get; private set; }
        public string ReportPath { get; private set; }
        public bool Reviewing { get; set; }
        public bool HideGui { get; set; }
        public static readonly float[] Frequencies={88.4f,94.2f,103.6f};
        ScenarioData database;
        int[] lastChannel;
        AYSHud hud;
        public string LastEvidenceAction { get; private set; }
        public bool LastEvidenceStored { get; private set; }
        public bool LastEvidencePhoto { get; private set; }
        public float LastEvidenceAt { get; private set; }

        void Awake()
        {
            hud=FindFirstObjectByType<AYSHud>();
            database=JsonUtility.FromJson<ScenarioData>(scenario.text);
            int seed=ReadNumber("--ays-seed",configuredSeed);
            int requestedDuration=ReadNumber("--ays-timer",timerSeconds);
            ResetRound(seed==0?Environment.TickCount:seed,requestedDuration);
        }

        static int ReadNumber(string key,int def)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i>=0 && i+1<args.Length && int.TryParse(args[i+1],out var n)?n:def;
        }

        public void ResetRound(int seed,float seconds=180)
        {
            Station=null; Notebook=Paused=false; Channel=0; ReportPath=null; LastEvidenceAction=null;
            lastChannel=new int[6];
            Round=new ScenarioRound(database,seed,seconds);
            if(hud)hud.ResetPcPageTimes();
            if(spawn && player)player.PlaceForReview(spawn.position,spawn.forward);
            UpdateInputMode();
        }

        public void StartRound()
        {
            Round.Start();
            UpdateInputMode();
        }

        void Update()
        {
            if(Round==null) return;
            if(!Paused && !Reviewing) Advance(Time.unscaledDeltaTime);
            SwitchFx=Mathf.MoveTowards(SwitchFx,0,Time.unscaledDeltaTime);
            if(Reviewing) return;
            var k=Keyboard.current;
            if(k==null) return;
            if(Round.Phase==RoundPhase.Search)
            {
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
                if(k.eKey.wasPressedThisFrame && !Notebook && !Paused && !Station && !player.Busy)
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
            else SelectChannel((Channel+3+delta)%3);
        }

        public void Advance(float dt)
        {
            bool searching=Round.Phase==RoundPhase.Search;
            Round.Tick(dt);
            if(searching && Round.Phase==RoundPhase.Message)
            {
                if(hud)hud.UpdatePcPageTiming();
                Station=null; Notebook=Paused=false;
                player.Return(true);
                audioRig.Tune(0); audioRig.Sms();
                UpdateInputMode();
            }
        }

        void UpdateInputMode()
        {
            if(!player)return;
            var walking=Round.Phase==RoundPhase.Search && !Station && !Notebook && !Paused && !Reviewing;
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
        public bool TryStation(AYSStation target)
        {
            if(!target || Round.Phase!=RoundPhase.Search || Station || Notebook || Paused || !player.BeginStation(target))return false;
            Station=target;
            SelectChannel(lastChannel[(int)Station.source]);
            UpdateInputMode();
            return true;
        }
        public void ExitStation()
        {
            if(!Station)return;
            audioRig.Tune(0);
            audioRig.UiTick(.56f);
            GUIUtility.hotControl=0;
            Station=null;player.Return();
            UpdateInputMode();
        }
        public bool Tuned => Station && (Station.source!=Source.Radio || Mathf.Abs(Frequency-Frequencies[Channel])<=.29f);
        public Story Current => Station && Tuned ? Round.Get(Station.source,Channel) : null;
        public void SelectChannel(int channel)
        {
            if(!Station || Round.Phase!=RoundPhase.Search)return;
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
            var story=Current;
            if(!Station || story==null || fragment<0 || fragment>=story.fragments.Length || Round.Phase!=RoundPhase.Search)return;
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
        public void Answer(int index)
        {
            var report=Round.Answer(index);
            if(report==null)return;
            if(hud)report.readArticles=hud.GetReadArticleSummaries();
            try
            {
                var folder=Path.Combine(Application.persistentDataPath,"Reports");
                Directory.CreateDirectory(folder);
                ReportPath=Path.Combine(folder,$"meteoryt_{DateTime.UtcNow:yyyyMMdd_HHmmss_fff}_{report.seed}.json");
                File.WriteAllText(ReportPath,JsonUtility.ToJson(report,true),System.Text.Encoding.UTF8);
            }
            catch(IOException ex){ Debug.LogError("Nie udało się zapisać lokalnego raportu. "+ex.Message); }
            catch(UnauthorizedAccessException ex){ Debug.LogError("Brak dostępu do katalogu raportów. "+ex.Message); }
            UpdateInputMode();
        }
    }
}
