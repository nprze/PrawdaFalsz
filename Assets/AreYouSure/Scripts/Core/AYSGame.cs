using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AreYouSure
{
    public sealed class AYSGame : MonoBehaviour
    {
        public TextAsset scenario;
        public Texture2D storyIllustration;
        public AYSPlayer player;
        public AYSStyle style;
        public AYSAudio audioRig;
        public AYSStation[] stations;
        public Transform spawn;
        public int configuredSeed;
        public bool useSceneStorySlots;
        public AYSSocialFeed CurrentFeed;
        // Feed posts published so far, oldest first. Two are there from the start, then one more every 5-9 seconds.
        // New posts wait for the intro: the first one comes FeedStartDelay seconds after the phone is first put away,
        // the following ones every 5-9 seconds.
        public PostSO[] VisiblePosts { get; private set; } = new PostSO[0];
        // How many of the published posts the player has already seen in the feed; the rest are new.
        public int ReadPosts { get; private set; }
        public void MarkFeedRead(int count) => ReadPosts=Mathf.Clamp(Mathf.Max(ReadPosts,count),0,publishedPosts);
        // Posts published since the feed was last opened; the phone notifies about them until the feed is opened again.
        public int NewPostsSinceFeedOpened => Mathf.Max(0,publishedPosts-ReadPosts);
        const int StartingPosts=2;
        const float PostGapMin=5,PostGapMax=9;
        int publishedPosts;
        // Unscaled time of the last post published during play; the phone buzzes when it changes.
        public float LastPostAt { get; private set; } = -100;
        float nextPostIn;
        const float FeedStartDelay=8;
        // Seconds until the feed clock starts; negative while it is still waiting for the phone to be put away.
        float feedStartIn;
        bool feedRunning;
        public ScenarioRound Round { get; private set; }
        public AYSStation Station { get; private set; }
        public bool PhoneOpen { get; private set; }
        public AYSStation BehindPhone => PhoneOpen ? Station : null;
        public bool Paused { get; private set; }
        public int Channel { get; private set; }
        public float Frequency { get; private set; }
        public float SwitchFx { get; private set; }
        public bool Reviewing { get; set; }
        public bool HideGui { get; set; }
        // Opening of the game: the phone is up in the middle of the screen and it is the only thing the player can use,
        // until the brother's message has been read (see AYSHud intro on the phone).
        public bool IntroActive { get; private set; }
        // The round lasts GameDuration seconds of play, counted down from the end of the intro (paused with the game).
        // When it runs out the game is over: every device is left, and the phone comes up in the middle of the screen
        // with a last message from the brother, the same way as in the intro. Nothing else can be used after that.
        public const float GameDuration=300;
        public float TimeLeft { get; private set; }=GameDuration;
        public bool GameOver { get; private set; }
        // Seconds of the round played so far (0 during the intro); events in the play report are stamped with it.
        public float RoundTime => GameDuration-TimeLeft;
        bool timerRunning;
        // A restart asked for by the HUD (button on the end screen); done at the start of the next Update, outside OnGUI.
        bool restartPending;
        public void RequestRestart() => restartPending=true;
        // Debug: pressing K twice quickly leaves 5 seconds on the timer.
        const float DebugDoubleTap=.35f;
        float lastDebugKey=-10;
        public static readonly float[] Frequencies={88.4f,94.2f,103.6f};
        // Stations without a story: nature sounds and music. The broadcast goes on air when its post is published.
        public static readonly float[] MusicFrequencies={91.6f,99.8f};
        public const float BroadcastFrequency=106.2f;
        public enum RadioSignal { None, Story, Bird, Music, Broadcast }
        // Round time at which the broadcast went on air, or -1 before its post is published.
        public float BroadcastStartedAt { get; private set; } = -1;
        ScenarioData database;
        int[] lastChannel;
        AYSHud hud;
        AYSStation phone;
        public AYSTelevision television { get; private set; }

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
            Station=null; PhoneOpen=false; Paused=false; Channel=0;
            lastChannel=new int[6];
            System.Collections.Generic.Dictionary<Source,int> slots=null;
            if (useSceneStorySlots)
            {
                slots=new();
                foreach (var station in stations)
                    if (station && station.source!=Source.Phone && station.readableSlots>0)
                        slots.Add(station.source,station.readableSlots);
            }
            Round=new ScenarioRound(database,seed,slots);
            if(hud)
            {
                hud.ResetPcPageTimes();
                hud.ResetPcBrowser();
                hud.ResetMediaExposure();
                hud.ResetPhoneView();
            }
            ResetFeed();
            if(spawn && player)player.PlaceForReview(spawn.position,spawn.forward);
            GameOver=false;
            TimeLeft=GameDuration;
            timerRunning=false;
            IntroActive=phone;
            if(IntroActive)OpenPhone();
            else feedStartIn=FeedStartDelay;
            UpdateInputMode();
        }

        // Called once the player has read the brother's message: from now on every action is available again.
        public void FinishIntro()
        {
            if(!IntroActive || GameOver)return;
            IntroActive=false;
            timerRunning=true;
            UpdateInputMode();
        }

        // The round's clock is counting down (after the intro, before the end).
        internal bool RoundRunning=>timerRunning && !GameOver;

        // From the pause menu: leave one second on the clock and resume, so the round ends at once.
        internal void FinishRoundEarly()
        {
            if(!RoundRunning)return;
            TimeLeft=Mathf.Min(TimeLeft,1);
            SetPause(false);
        }

        void TickTimer(float dt)
        {
            if(!timerRunning)return;
            TimeLeft=Mathf.Max(0,TimeLeft-dt);
            if(TimeLeft<=0)EndGame();
        }

        void EndGame()
        {
            timerRunning=false;
            GameOver=true;
            if(hud)hud.StopMediaExposure();
            GUIUtility.hotControl=0;
            GUIUtility.keyboardControl=0;
            var device=Station;
            Station=null;
            if(device)
            {
                audioRig.Tune(0);
                player.Return();
            }
            IntroActive=true;
            if(hud)hud.BeginEnding();
            OpenPhone();
            UpdateInputMode();
        }

        void Update()
        {
            if(Round==null) return;
            if(restartPending)
            {
                restartPending=false;
                ResetRound(Environment.TickCount);
                return;
            }
            SwitchFx=Mathf.MoveTowards(SwitchFx,0,Time.unscaledDeltaTime);
            if(!Paused && !GameOver)TickFeed(Time.unscaledDeltaTime);
            if(!Paused)TickTimer(Time.unscaledDeltaTime);
            if(audioRig)
            {
                // Noise between stations follows the signal, so it also stops when the broadcast goes on air.
                if(Station && Station.source==Source.Radio)audioRig.Tune(Tuned?0:.65f);
                audioRig.RadioProgram(RadioProgram(out float programAt,out _),programAt,Paused);
            }
            if(Reviewing) return;
            var k=Keyboard.current;
            if(k==null) return;
            if(k.kKey.wasPressedThisFrame && GUIUtility.keyboardControl==0)
            {
                if(Time.unscaledTime-lastDebugKey<=DebugDoubleTap && !GameOver)
                {
                    TimeLeft=Mathf.Min(TimeLeft,5);
                    lastDebugKey=-10;
                }
                else lastDebugKey=Time.unscaledTime;
            }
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
                // During the intro Esc only opens the pause menu; it never leaves or navigates the phone.
                else if(IntroActive)SetPause(true);
                else if(PhoneOpen)
                {
                    if(!hud || !hud.PhoneBack())ClosePhone();
                }
                else if(Station && (Station.source!=Source.Computer || !hud || !hud.PcBrowserVisible))
                {
                    if(!hud || !hud.DeviceBack())ExitStation();
                }
                else SetPause(true);
            }
            // Until the intro is over the phone (drawn by the HUD) is the only thing that reacts.
            if(IntroActive) return;
            if(Paused || player.Busy || GUIUtility.keyboardControl!=0)return;
            // Space closes the phone first. With the phone put away it can advance a window conversation.
            if(k.spaceKey.wasPressedThisFrame)
            {
                if(PhoneOpen)ClosePhone();
                else if(Station && Station.source==Source.Window)hud?.AdvanceWindow(1);
                else OpenPhone();
            }
            if(k.eKey.wasPressedThisFrame)
            {
                if(Station)ExitStation();
                else if(player.HoveredDoor)player.HoveredDoor.Toggle();
                else TryStation(player.Hovered);
            }
            if(Station && !Paused && !player.Busy)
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
            var walking=!Station && !IntroActive && !Paused && !Reviewing;
            player.controls=walking;
            bool lockCursor=walking&&!PhoneOpen;
            Cursor.lockState=lockCursor?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!lockCursor;
        }

        void ResetFeed()
        {
            var posts=CurrentFeed?CurrentFeed.Posts:null;
            if(posts!=null)foreach(var post in posts)if(post)post.SetDisplayComments(false);
            publishedPosts=Mathf.Min(StartingPosts,posts?.Length??0);
            ReadPosts=0;
            feedRunning=false;
            feedStartIn=-1;
            nextPostIn=UnityEngine.Random.Range(PostGapMin,PostGapMax);
            PublishPosts();
            BroadcastStartedAt=-1;
            foreach(var shown in VisiblePosts)NoteBroadcastAnnouncement(shown);
            if(television)television.ShowAdsOnAllChannels();
        }

        void TickFeed(float dt)
        {
            if(!CurrentFeed||CurrentFeed.Posts==null||publishedPosts>=CurrentFeed.Posts.Length)return;
            if(!feedRunning)
            {
                if(feedStartIn<0)return;
                feedStartIn-=dt;
                if(feedStartIn>0)return;
                feedRunning=true;
                nextPostIn=0;   // the first post comes right away, the gaps apply from the next one
            }
            nextPostIn-=dt;
            if(nextPostIn>0)return;
            publishedPosts++;
            nextPostIn+=UnityEngine.Random.Range(PostGapMin,PostGapMax);
            LastPostAt=Time.unscaledTime;
            PublishPosts();
            if(audioRig)audioRig.Notification();
            var post=VisiblePosts[publishedPosts-1];
            if(post && post.StartsTvNews && television)television.ShowNewsFor(post.TvNewsSeconds);
            NoteBroadcastAnnouncement(post);
        }

        // The post announcing the radio broadcast puts it on air.
        void NoteBroadcastAnnouncement(PostSO post)
        {
            var sounds=audioRig?audioRig.Sounds:null;
            if(post && sounds && post==sounds.broadcastAnnouncement && BroadcastStartedAt<0)BroadcastStartedAt=RoundTime;
        }

        // A post is published whole, with all of its comments at once.
        void PublishPosts()
        {
            var posts=CurrentFeed?CurrentFeed.Posts:null;
            VisiblePosts=new PostSO[publishedPosts];
            for(int i=0;i<publishedPosts;i++)VisiblePosts[i]=posts[i];
        }

        public void SetPause(bool value)
        {
            if(Paused!=value)GUIUtility.hotControl=0;
            if(!value && hud)hud.CommitMouseSensitivity();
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
            audioRig.UI(Source.Phone);
            UpdateInputMode();
            return true;
        }

        internal void ClosePhone()
        {
            if(!PhoneOpen || IntroActive)return;
            if(hud)hud.StopMediaExposure();
            audioRig.UiTick(.56f);
            GUIUtility.hotControl=0;
            GUIUtility.keyboardControl=0;
            PhoneOpen=false;
            if(hud)hud.OnPhoneClosed();
            // The first time the phone is put away after the intro, the feed clock is set going.
            if(!feedRunning && feedStartIn<0)feedStartIn=FeedStartDelay;
            UpdateInputMode();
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
            if(!target || target==phone || Station || IntroActive || Paused || !player.BeginStation(target))return false;
            Station=target;
            SelectChannel(lastChannel[(int)Station.source]);
            UpdateInputMode();
            return true;
        }
        public void ExitStation()
        {
            if(!Station || IntroActive)return;
            if(hud)
            {
                hud.StopMediaExposure();
                if(Station.source==Source.Computer)hud.StopPcPageTiming();
            }
            audioRig.UiTick(.56f);
            GUIUtility.hotControl=0;
            GUIUtility.keyboardControl=0;
            audioRig.Tune(0);
            Station=null;
            player.Return();
            UpdateInputMode();
        }
        public RadioSignal Signal
        {
            get
            {
                if(!Station || Station.source!=Source.Radio)return RadioSignal.None;
                if(Mathf.Abs(Frequency-Frequencies[Channel])<=.29f)return RadioSignal.Story;
                if(Mathf.Abs(Frequency-MusicFrequencies[0])<=.29f)return RadioSignal.Bird;
                if(Mathf.Abs(Frequency-MusicFrequencies[1])<=.29f)return RadioSignal.Music;
                if(BroadcastStartedAt>=0 && Mathf.Abs(Frequency-BroadcastFrequency)<=.29f)return RadioSignal.Broadcast;
                return RadioSignal.None;
            }
        }
        public bool Tuned => Station && (Station.source!=Source.Radio || Signal!=RadioSignal.None);
        public Story Current => Station && (Station.source!=Source.Radio || Signal==RadioSignal.Story) ? Round.Get(Station.source,Channel) : null;

        // What the radio plays now: the clip, where in it (at) and, on the broadcast, which part (else -1).
        public AudioClip RadioProgram(out float at,out int part)
        {
            at=0;part=-1;
            var sounds=audioRig?audioRig.Sounds:null;
            if(!sounds)return null;
            switch(Signal)
            {
                case RadioSignal.Story: at=RoundTime; return Channel<sounds.storyStations.Length?sounds.storyStations[Channel]:null;
                case RadioSignal.Bird: at=RoundTime; return sounds.birdStation;
                case RadioSignal.Music: at=RoundTime; return sounds.musicStation;
                case RadioSignal.Broadcast:
                    float total=0;
                    foreach(var clip in sounds.broadcast)if(clip)total+=clip.length;
                    if(total<=0)return null;
                    float t=Mathf.Repeat(RoundTime-BroadcastStartedAt,total);
                    for(int i=0;i<sounds.broadcast.Length;i++)
                    {
                        var clip=sounds.broadcast[i];
                        if(!clip)continue;
                        if(t<clip.length){at=t;part=i;return clip;}
                        t-=clip.length;
                    }
                    return null;
                default: return null;
            }
        }
        public void SelectChannel(int channel)
        {
            if(!Station)return;
            Channel=Mathf.Clamp(channel,0,ChannelCount(Station.source)-1);
            lastChannel[(int)Station.source]=Channel;
            if(Station.source==Source.Radio)
            {
                Frequency=Frequencies[Channel];Station.Tune(Frequency);audioRig.Tune(0);
            }
            var story=Round.Get(Station.source,Channel);
            if(story!=null)
            {
                if(!useSceneStorySlots)Round.Note(Station.source,story);
                Station.Present(story,storyIllustration,Channel);
            }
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
            if(!useSceneStorySlots && Signal==RadioSignal.Story && Round.Get(Station.source,Channel)!=null) Round.Note(Station.source,Round.Get(Station.source,Channel));
        }
    }
}
