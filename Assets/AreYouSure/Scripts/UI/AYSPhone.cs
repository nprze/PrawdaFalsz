using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color PhoneWhite=new(.953f,.963f,.969f), PhoneInk=new(.085f,.134f,.174f);
        static readonly Color PhoneBlue=new(.122f,.335f,.447f), PhoneMuted=new(.29f,.36f,.42f);
        static readonly Color PhoneLine=new(.13f,.24f,.31f,.16f);
        static readonly Color PhoneClockInk=Color32From(210,73,49), PhoneScreen=Color32From(236,245,245);
        static readonly string[] PhoneNames={"SMS","Krąg","Tower Stack"};
        static readonly Icon[] PhoneIcons={Icon.Mail,Icon.Feed,Icon.Stack};
        static readonly int[] PhoneLauncherOrder={2,0,1};
        // The game icon occupies only this part of the supplied 1920 × 1080 texture.
        static readonly Rect PhoneGameIconUv=new(476f/1920f,246f/1080f,614f/1920f,620f/1080f);
        Texture2D phoneStartArt,phoneNotificationArt,phoneBellArt;
        Texture2D[] phoneAppArt;

        // Opening of the game, played out on the phone: START GRY -> the brother's message arrives -> the player reads it.
        // Reply: the brother's message has been read and the player still has to answer it.
        enum IntroStep { Start, Waiting, Arrived, Reply, Done }
        const string BrotherName="Braciak", BrotherTime="18:53";
        const string IntroReplyText="Nie wiem, ale się dowiem!";
        const string BrotherText="Ej! Ogarniasz, że media podkręcają na maxa kolory temperatury, żeby nami manipulować?!? WTF";
        const float BrotherDelay=1.6f;
        // The brother's last message, which ends the game when the timer runs out (see AYSGame.EndGame).
        const string BrotherEndText="To jak z tymi mapami? To jest jakaś masakra, co?";
        bool ending, endingRead;
        // The player's reply to the brother's last message (index in EndingAnswers), -1 until chosen.
        int endingAnswer=-1;
        internal static readonly string[] EndingAnswers=
        {
            "Tak, zgadzam się.",
            "Nie, nie zgadzam się.",
            "Nie wiem."
        };
        IntroStep introStep;
        float introMessageAt;
        // The phone stays in the middle of the screen from the start of the game until it is put away for the first time.
        bool introPhone;
        float phoneCenter;
        // How far the phone is brought towards the camera during the intro (0 = normal size, 1 = close up).
        float phoneZoom;
        // How much of the phone the close up shows; eases towards more when the reply or the ending needs room.
        float zoomShown=PhoneZoomShown;
        // Part of the phone, from its top, that fills the screen height in the close up.
        const float PhoneZoomShown=.62f, EndingZoomShown=.8f;
        bool BrotherArrived=>introStep>=IntroStep.Arrived;
        bool BrotherRead=>introStep==IntroStep.Done;
        PhonePage phonePage;
        Vector2 phoneScroll;
        Story phonePhotoStory;
        int phonePhotoIndex;
        static readonly Color SotialSeparator=new(.2f,.2f,.2f);
        Vector2 SocialScroll,UserScroll;
        AccountSO CurrentlySelectedUser;
        float phonePageChange;
        float phoneRaise;
        int phoneRaiseFrame=-1;
        const float PhonePeek=112;

        class GifAnim
        {
            public float FrameTime;
            public int FrameCounter;
            public Texture2D[] Frames;
            public Texture2D CurrentImage;
            public void UpdateAnim()
            {

                if (Frames == null || Frames.Length == 0) return;

                FrameTime += Time.deltaTime;

                if (FrameTime >= 0.08f)
                {
                    FrameTime = 0f;
                    FrameCounter = (FrameCounter + 1) % Frames.Length;

                }

                CurrentImage = Frames[FrameCounter];
            }
        }

        // logo        
        GifAnim LogoAnim;
        GifAnim HeartAnim;
        GifAnim TimeAnim;

        Texture2D UserImage;

        GUIStyle ContentStyle;
        GUIStyle CreatorStyle;
        GUIStyle NameStyle;
        GUIStyle BackButtonStyle;
        GUIStyle DescriptionStyle;
        GUIStyle FollowersStyle;
        Color BackgroundColor = new Color(0.4f, 0.4f, 0.4f);

        internal void ResetPhoneView()
        {
            phonePage=PhonePage.Intro;
            phonePhotoStory=null;
            phoneScroll=Vector2.zero;
            introStep=IntroStep.Start;
            introPhone=true;
            phoneCenter=1;
            phoneZoom=1;
            zoomShown=PhoneZoomShown;
            chatBottom=chatOffset=0;
            ReturnToPhoneFeed();
            SocialScroll=Vector2.zero;
            ReleasePhoneGame();
            towerBestFromClosedGame=null;
            ending=false;
            endingRead=false;
            endingAnswer=-1;
            playReport=null;
        }

        // The time is up: the phone comes back to the middle of the screen, close up, with the brother's new message.
        internal void BeginEnding()
        {
            ending=true;
            endingRead=false;
            introPhone=true;
            phonePage=PhonePage.Intro;
            phonePageChange=Time.unscaledTime;
            phonePhotoStory=null;
            phoneScroll=Vector2.zero;
            CurrentlySelectedUser=null;
            ReleasePhoneGame();
            game.audioRig?.Sms();
        }

        // Time left in the round as m:ss, shown on the resting phone instead of the clock.
        string TimerText
        {
            get
            {
                int seconds=Mathf.CeilToInt(game.TimeLeft);
                return $"{seconds/60}:{seconds%60:00}";
            }
        }

        internal bool PhoneBack()
        {
            if(phonePhotoStory!=null)
            {
                phonePhotoStory=null;
                game.audioRig?.UiTick();
                return true;
            }
            if(phonePage is PhonePage.Home or PhonePage.Intro)return false;
            if(phonePage==PhonePage.Feed && CurrentlySelectedUser)
            {
                ReturnToPhoneFeed();
                game.audioRig?.UiTick();
                return true;
            }
            GoPhone(PhonePage.Home);
            return true;
        }
        Texture2D[] LoadGif(string path)
        {
            var frames = new List<Texture2D>();
            var delays = new List<float>();

            using (var decoder = new MG.GIF.Decoder(Resources.Load<TextAsset>(path).bytes))
            {
                var img = decoder.NextImage();

                while (img != null)
                {
                    frames.Add(img.CreateTexture());
                    delays.Add(img.Delay / 1000f);
                    img = decoder.NextImage();
                }
            }

            return frames.ToArray();
        }

        private void Awake()
        {
            LogoAnim = new GifAnim();
            TimeAnim = new GifAnim();
            HeartAnim = new GifAnim();
            LogoAnim.Frames = LoadGif("Phone/logo");
            TimeAnim.Frames = LoadGif("Phone/time");
            HeartAnim.Frames = LoadGif("Phone/heart");
            UserImage = Resources.Load<Texture2D>("Phone/User");

            if (game != null)
            {
                foreach (PostSO Post in game.CurrentFeed.Posts)
                {
                    Post.SetVisited(false);
                }
            }
        }

        void GoPhone(PhonePage page)
        {
            phonePage=page;
            phonePageChange=Time.unscaledTime;
            phoneScroll=Vector2.zero;
            phonePhotoStory=null;
            game.audioRig?.UiTick();
        }

        void OpenPhoneApp(int id)
        {
            switch(id)
            {
                case 0:
                    OpenBrotherChat();
                    break;
                case 1:
                    ReturnToPhoneFeed();
                    GoPhone(PhonePage.Feed);
                    break;
                case 2:
                    StartPhoneGame();
                    GoPhone(PhonePage.TowerStack);
                    break;
            }
        }

        void OpenBrotherChat()=>GoPhone(PhonePage.Sms);

        void StartIntro()
        {
            if(introStep!=IntroStep.Start)return;
            introStep=IntroStep.Waiting;
            introMessageAt=Time.unscaledTime+BrotherDelay;
            game.audioRig?.UiTick();
        }

        void TickIntro()
        {
            if(introStep!=IntroStep.Waiting || Time.unscaledTime<introMessageAt)return;
            introStep=IntroStep.Arrived;
            game.audioRig?.Sms();
        }

        // Reading the brother's message brings up the reply; sending it ends the intro and gives back all the other controls.
        void ReadBrotherMessage()
        {
            if(introStep!=IntroStep.Arrived)return;
            introStep=IntroStep.Reply;
            game.audioRig?.UiTick();
        }

        void SendIntroReply()
        {
            if(introStep!=IntroStep.Reply)return;
            introStep=IntroStep.Done;
            game.audioRig?.UiTick();
            game.FinishIntro();
        }

        internal void OnPhoneClosed()
        {
            introPhone=false;
            // A phone put away while in the messages opens next time on the home screen.
            if(phonePage==PhonePage.Sms && !ending)ReturnPhoneToHome();
        }

        void ReturnPhoneToHome()
        {
            introPhone=false;
            phonePage=PhonePage.Home;
            phonePhotoStory=null;
            phoneScroll=Vector2.zero;
        }

        static Rect PhoneCloseRect(Rect shell) => new(shell.xMax+8,shell.y+3,37,35);

        void Phone(Rect shell)
        {
            TickIntro();
            bool intro=game.IntroActive;
            var display=new Rect(shell.x+7,shell.y+7,shell.width-14,shell.height-14);
            bool system=phonePage is PhonePage.Intro or PhonePage.Home or PhonePage.Notifications;
            bool towerTheme=phonePage==PhonePage.TowerStack;
            var ui=PhoneFrame(shell,display,system,towerTheme);
            // During the intro the phone cannot be put away, so it has no close button.
            if(!intro && QuietButton(PhoneCloseRect(shell),"",Icon.Close,Cream,Petrol))
            {
                game.ClosePhone();
                return;
            }
            // Once the message has been read, the phone still in the middle shows how to put it away.
            if(!intro && introPhone && showHints)
            {
                var hint=new Rect(shell.center.x-108,shell.yMax+10,216,30);
                Shape(hint,WithAlpha(Night,.90f),4);
                Key(new Rect(hint.x+8,hint.y+4,57,22),"Spacja",Cream);
                Text(new Rect(hint.x+73,hint.y,hint.width-79,hint.height),"Schowaj telefon",Face.Sans,15,Cream,true,TextAnchor.MiddleLeft);
            }

            if(phonePhotoStory!=null)
                PhotoDetail(new Rect(display.x+4,display.y+34,display.width-8,display.height-83),Source.Phone);
            else switch(phonePage)
            {
                case PhonePage.Intro: PhoneIntro(display); break;
                case PhonePage.Home: PhoneHome(display); break;
                case PhonePage.Notifications: PhoneNotifications(display); break;
                case PhonePage.Sms: PhoneChat(display); break;
                case PhonePage.Feed: PhoneSocial(display); break;
                case PhonePage.TowerStack: PhoneTowerStack(display); break;
            }

            // During the intro there is nowhere else to go, so the navigation bar has no buttons.
            if(!intro)
            {
                if(phonePage!=PhonePage.Home)
                {
                    var back=new Rect(display.x+17,display.yMax-40,41,31);
                    var home=new Rect(display.center.x-37,display.yMax-40,74,31);
                    Color hover=WithAlpha(ui,.17f);
                    if(QuietButton(back,"",Icon.Back,ui,hover))PhoneBack();
                    if(QuietButton(home,"",Icon.Home,ui,hover))GoPhone(PhonePage.Home);
                }
                Shape(new Rect(display.center.x-32,display.yMax-7,64,3),WithAlpha(ui,.47f),1.5f);
            }

            float fade=1-Mathf.SmoothStep(0,1,(Time.unscaledTime-phonePageChange)/.15f);
            if(fade>.001f)
                Fill(new Rect(display.x+5,display.y+33,display.width-10,display.height-80),WithAlpha(Night,.16f*fade));
        }

        // Raise amount eased towards 1 while the phone is in use and towards 0 when it is put away.
        Rect PhoneShell(float w,float h)
        {
            if(phoneRaiseFrame!=Time.frameCount)
            {
                phoneRaiseFrame=Time.frameCount;
                float step=AYSAccessibility.Current.reduceMotion?2f:Time.unscaledDeltaTime;
                phoneRaise=Mathf.MoveTowards(phoneRaise,game.PhoneOpen?1:0,step*4.2f);
                // Move out of the player's line of sight as soon as walking is available.
                phoneCenter=Mathf.MoveTowards(phoneCenter,game.IntroActive&&game.PhoneOpen?1:0,step*4.2f);
                // The close up lasts until the brother's message has been read, then the phone eases back to normal size.
                // At the end of the game the close up lasts until the brother's last message has been read.
                phoneZoom=Mathf.MoveTowards(phoneZoom,game.IntroActive&&game.PhoneOpen&&!(ending&&endingRead)?1:0,step*2.2f);
                zoomShown=Mathf.MoveTowards(zoomShown,ending||introStep==IntroStep.Reply?EndingZoomShown:PhoneZoomShown,step*.5f);
            }
            float height=Mathf.Min(h-79,641),width=height*.565f;
            float raised=(h-height-24)*.5f, lowered=h-PhonePeek;
            float x=Mathf.Lerp(w-width-54,(w-width)*.5f,Mathf.SmoothStep(0,1,phoneCenter));
            var shell=new Rect(x,Mathf.LerpUnclamped(lowered,raised,Mathf.SmoothStep(0,1,phoneRaise)),width,height);
            shell.position+=PostBuzz();
            return shell;
        }

        // GUI transform that brings the phone close to the camera during the intro: the upper part of the phone
        // (start button, message) fills the screen. Input goes through the same transform, so clicks still land.
        Matrix4x4 PhoneZoom(Rect shell,float w,float h)
        {
            float t=Mathf.SmoothStep(0,1,phoneZoom);
            if(t<.001f)return Matrix4x4.identity;
            // At the end of the game a little more of the phone is shown, so the restart button under the messages fits.
            float shown=zoomShown;
            float scale=Mathf.Lerp(1,Mathf.Max(1,h/(shell.height*shown)),t);
            var pivot=new Vector2(shell.center.x,shell.y+shell.height*shown*.5f);
            var target=Vector2.Lerp(pivot,new Vector2(w*.5f,h*.5f),t);
            return Matrix4x4.Translate(target)*Matrix4x4.Scale(new Vector3(scale,scale,1))*Matrix4x4.Translate(-pivot);
        }

        // A new feed post makes the phone buzz: a strong shake while it is put away, a light one while it is in use.
        const float BuzzTime=.6f, FlashTime=.9f;
        Vector2 PostBuzz()
        {
            if(AYSAccessibility.Current.reduceMotion) return Vector2.zero;
            float age=Time.unscaledTime-game.LastPostAt;
            float duration=Mathf.Lerp(BuzzTime,BuzzTime*.5f,phoneRaise);
            if(age<0||age>duration||game.Paused)return Vector2.zero;
            float strength=Mathf.Lerp(9,2.5f,phoneRaise)*(1-age/duration);
            float t=age*55;
            return new Vector2(Mathf.Sin(t)*strength,Mathf.Sin(t*1.37f+1.1f)*strength*.35f);
        }

        // The resting phone also lights its screen up for a moment.
        void PostFlash(Rect display)
        {
            if(AYSAccessibility.Current.reduceMotion) return;
            float age=Time.unscaledTime-game.LastPostAt;
            if(age<0||age>FlashTime||phoneRaise>.01f)return;
            float glow=age<.08f?age/.08f:1-(age-.08f)/(FlashTime-.08f);
            Shape(display,WithAlpha(Color.white,.55f*glow),19);
        }

        Color PhoneFrame(Rect shell,Rect display,bool system,bool towerTheme=false)
        {
            Shape(new Rect(shell.x+4,shell.y+7,shell.width,shell.height),new Color(.01f,.019f,.025f,.56f),27);
            Shape(shell,Color32From(58,52,54),26);
            Shape(new Rect(shell.x+2,shell.y+2,shell.width-4,shell.height-4),Color32From(23,22,25),24);
            Shape(display,towerTheme?TowerSurface:system?PhoneScreen:PhoneWhite,19);
            if(system)
            {
                if(!phoneBackdrop)phoneBackdrop=Resources.Load<Texture2D>("AYS07/PhoneWallpaper");
                if(phoneBackdrop)GUI.DrawTexture(display,phoneBackdrop,ScaleMode.StretchToFill,true,0,Color.white,0,19);
            }
            var ui=towerTheme?TowerText:PhoneInk;
            Shape(new Rect(display.center.x-26,display.y+7,52,8),Color32From(24,22,25),4);
            Text(new Rect(display.x+17,display.y+8,78,25),"18:53",Face.System,13,ui,true);
            var battery=new Rect(display.xMax-43,display.y+14,23,10);
            Stroke(battery,ui,1);
            Fill(new Rect(battery.x+2,battery.y+2,16,6),ui);
            Fill(new Rect(battery.xMax,battery.y+3,3,4),ui);
            for(int i=0;i<4;i++)Fill(new Rect(battery.x-19+i*3,battery.yMax-3-i*2,2,3+i*2),ui);
            return ui;
        }

        // The edge of the phone stays visible in the lower right corner while it is not in use.
        void PhoneAtRest(Rect shell)
        {
            var display=new Rect(shell.x+7,shell.y+7,shell.width-14,shell.height-14);
            PhoneFrame(shell,display,true);
            Text(new Rect(display.x,display.y+34,display.width,40),TimerText,Face.System,30,PhoneClockInk,true,TextAnchor.MiddleCenter);
            PostFlash(display);
            if(showHints&&phoneRaise<.01f)Key(new Rect(shell.x-66,shell.y+12,57,22),"Spacja",Cream);
        }

        void PhoneIntro(Rect r)
        {
            Text(new Rect(r.x+15,r.y+62,r.width-30,39),"5 grudnia",Face.System,22,PhoneClockInk,false,TextAnchor.MiddleCenter);
            Text(new Rect(r.x+10,r.y+93,r.width-20,99),"18:53",Face.System,69,PhoneClockInk,true,TextAnchor.MiddleCenter);
            var panel=new Rect(r.x+18,r.y+213,r.width-36,65);
            if(ending)
            {
                LockWidget(panel,Icon.Mail,BrotherName,BrotherEndText,!endingRead);
                if(Hit(panel))OpenBrotherChat();
            }
            else switch(introStep)
            {
                case IntroStep.Start:
                    if(PhoneStartButton(r))StartIntro();
                    break;
                case IntroStep.Waiting:
                    break;
                case IntroStep.Arrived:
                case IntroStep.Reply:
                    if(PhoneNotificationPanelButton(PhoneNotificationPanel(r),Icon.Mail,BrotherName,BrotherText))
                        OpenBrotherChat();
                    break;
                // Previous unlock button for IntroStep.Done. The phone now opens on Home.
                // var unlock=new Rect(r.center.x-82,r.yMax-56,164,34);
                // Shape(unlock,WithAlpha(Color.white,.72f),17);
                // if(QuietButton(unlock,"Odblokuj",Icon.Home,PhoneInk,WithAlpha(PhoneInk,.12f)))GoPhone(PhonePage.Home);
            }
            Shape(new Rect(r.center.x-32,r.yMax-8,64,3),WithAlpha(PhoneInk,.47f),1.5f);
        }

        void LockWidget(Rect panel,Icon icon,string title,string detail,bool highlight)
        {
            bool over=panel.Contains(Event.current.mousePosition);
            var fill=new Color(.08f,.116f,.159f,.83f);
            if(highlight)fill=Color.Lerp(fill,PhoneBlue,.55f+.25f*AYSAccessibility.MotionWave(Time.unscaledTime*3.2f));
            Shape(panel,over?Color.Lerp(fill,Cream,.12f):fill,8);
            Glyph(icon,new Rect(panel.x+13,panel.y+19,24,24),Cream);
            Text(new Rect(panel.x+49,panel.y+12,panel.width-57,21),title,Face.System,17,Cream,true);
            Text(new Rect(panel.x+49,panel.y+35,panel.width-57,21),detail,Face.System,13,Pale);
        }

        bool PhoneStartButton(Rect r)
        {
            if(!phoneStartArt)phoneStartArt=Resources.Load<Texture2D>("AYS07/PhoneStart");
            float width=r.width*.79f;
            var start=new Rect(r.center.x-width*.5f,r.y+r.height*.37f,width,width*295f/864f);
            if(phoneStartArt)
                GUI.DrawTexture(start,phoneStartArt,ScaleMode.ScaleToFit);
            else Shape(start,Color32From(255,136,68),start.height*.5f);
            bool hover=GUI.enabled&&start.Contains(Event.current.mousePosition);
            Text(start,"START GRY",Face.System,hover?34:32,PhoneInk,false,TextAnchor.MiddleCenter);
            return Hit(start);
        }

        static Rect PhoneNotificationPanel(Rect r)
        {
            float width=r.width*.78f;
            return new Rect(r.center.x-width*.5f,r.y+r.height*.37f,width,width*334f/845f);
        }

        bool PhoneNotificationPanelButton(Rect panel,Icon icon,string title,string detail)
        {
            DrawPhoneNotification(panel);
            Color ink=GUI.enabled&&panel.Contains(Event.current.mousePosition)?Color32From(195,54,30):PhoneInk;
            Glyph(icon,new Rect(panel.x+14,panel.y+13,23,23),ink);
            Text(new Rect(panel.x+47,panel.y+10,panel.width-62,22),title,Face.System,17,PhoneInk,true);
            Text(new Rect(panel.x+47,panel.y+33,panel.width-62,panel.height-48),detail,Face.System,13,PhoneInk);
            return Hit(panel);
        }

        void DrawPhoneNotificationShortcut(Rect r)
        {
            int newPosts=game.NewPostsSinceFeedOpened;
            string detail=newPosts>0?$"{FeedAppName}: {NewPostsText(newPosts)}":"Brak nowych powiadomień";
            if(PhoneNotificationPanelButton(PhoneNotificationPanel(r),Icon.Bell,"Powiadomienia",detail))
                GoPhone(PhonePage.Notifications);
        }

        void PhoneHome(Rect r)
        {
            PhoneLauncherHeader(r,true);
            DrawPhoneNotificationShortcut(r);
            DrawPhoneLauncher(r);
        }

        void PhoneLauncherHeader(Rect r,bool showNotifications)
        {
            float top=r.y+r.height*.12f;
            float dateCenter=showNotifications?r.center.x-14:r.center.x;
            Text(new Rect(dateCenter-54,top,108,25),"5 grudnia",Face.System,18,PhoneClockInk,false,TextAnchor.MiddleCenter);
            if(showNotifications)
            {
                var bell=new Rect(r.center.x+34,top,28,24);
                if(!phoneBellArt)phoneBellArt=Resources.Load<Texture2D>("AYS07/PhoneBellIcon");
                var icon=new Rect(bell.x+4,bell.y+3,16,18);
                if(GUI.enabled&&bell.Contains(Event.current.mousePosition))Shape(bell,WithAlpha(PhoneInk,.10f),5);
                if(phoneBellArt)GUI.DrawTexture(icon,phoneBellArt,ScaleMode.ScaleToFit);
                else Glyph(Icon.Bell,icon,PhoneInk);
                CountBadge(bell,NotificationCount);
                if(Hit(bell))GoPhone(PhonePage.Notifications);
            }
            Text(new Rect(r.x+12,top+23,r.width-24,85),"18:53",Face.Mono,65,PhoneClockInk,false,TextAnchor.MiddleCenter);
        }

        void DrawPhoneLauncher(Rect r)
        {
            phoneAppArt??=new[]{
                Resources.Load<Texture2D>("AYS07/PhoneMessagesIcon"),
                Resources.Load<Texture2D>("AYS07/PhoneCircleIcon"),
                Resources.Load<Texture2D>("AYS07/PhoneGameIcon")
            };
            const float gap=13;
            float tileSize=(r.width-68-2*gap)/3;
            float left=r.center.x-(3*tileSize+2*gap)*.5f;
            for(int slot=0;slot<PhoneLauncherOrder.Length;slot++)
            {
                int app=PhoneLauncherOrder[slot];
                var tile=new Rect(left+slot*(tileSize+gap),r.y+r.height*.72f,tileSize,tileSize);
                var cell=new Rect(tile.x,tile.y,tile.width,tile.height+24);
                bool hover=GUI.enabled&&cell.Contains(Event.current.mousePosition);
                Shape(tile,PhoneInk,14);
                Shape(new Rect(tile.x+1.5f,tile.y+1.5f,tile.width-3,tile.height-3),
                    hover?Color.white:PhoneScreen,12.5f);
                var icon=new Rect(tile.x+12,tile.y+12,tile.width-24,tile.height-24);
                if(!phoneAppArt[app])Glyph(PhoneIcons[app],icon,PhoneInk);
                else if(app==2)GUI.DrawTextureWithTexCoords(icon,phoneAppArt[app],PhoneGameIconUv);
                else GUI.DrawTexture(icon,phoneAppArt[app],ScaleMode.ScaleToFit);
                Text(new Rect(tile.x-4,tile.yMax+4,tile.width+8,20),PhoneNames[app],Face.System,14,PhoneInk,false,TextAnchor.MiddleCenter);
                if(app==0&&BrotherArrived&&!BrotherRead)
                    Shape(new Rect(tile.xMax-13,tile.y+6,7,7),Color32From(226,72,44),3.5f);
                if(Hit(cell))OpenPhoneApp(app);
            }
        }

        void DrawPhoneNotification(Rect bubble)
        {
            if(!phoneNotificationArt)phoneNotificationArt=Resources.Load<Texture2D>("AYS07/PhoneNotification");
            if(phoneNotificationArt)GUI.DrawTexture(bubble,phoneNotificationArt,ScaleMode.StretchToFill);
            else Shape(bubble,Color32From(249,183,158),10);
        }

        const string FeedAppName="Krąg";

        // Unread brother's message plus one entry for the feed posts that came since the phone was last used.
        int NotificationCount => (BrotherArrived&&!BrotherRead?1:0)+(game.NewPostsSinceFeedOpened>0?1:0);

        static string NewPostsText(int n)
        {
            int tens=n%100, ones=n%10;
            if(n==1)return "1 nowy post";
            if(ones>=2&&ones<=4&&(tens<12||tens>14))return $"{n} nowe posty";
            return $"{n} nowych postów";
        }

        void CountBadge(Rect tile,int count)
        {
            if(count<=0)return;
            var badge=new Rect(tile.xMax-12,tile.y-5,17,17);
            Shape(badge,new Color(.86f,.27f,.25f),8.5f);
            Text(badge,count.ToString(),Face.System,11,Cream,true,TextAnchor.MiddleCenter);
        }

        void PhoneNotifications(Rect r)
        {
            Text(new Rect(r.x+22,r.y+64,r.width-44,46),"Powiadomienia",Face.System,26,PhoneInk,true);
            float y=r.y+132;
            int newPosts=game.NewPostsSinceFeedOpened;
            if(newPosts>0)
            {
                if(NotificationLine(new Rect(r.x+18,y,r.width-36,72),Icon.Feed,FeedAppName,NewPostsText(newPosts)))
                    OpenPhoneApp(1);
                y+=80;
            }
            // A message that has been read is no longer a notification.
            if(BrotherArrived&&!BrotherRead)
            {
                if(NotificationLine(new Rect(r.x+18,y,r.width-36,72),Icon.Mail,BrotherName,BrotherText))OpenBrotherChat();
                y+=80;
            }
            if(y==r.y+132)Text(new Rect(r.x+22,y,r.width-44,30),"Brak powiadomień",Face.System,15,PhoneMuted);
        }

        bool NotificationLine(Rect line,Icon icon,string title,string detail)
        {
            Shape(line,line.Contains(Event.current.mousePosition)?new Color(.22f,.30f,.39f,.94f):new Color(.10f,.16f,.23f,.90f),7);
            Glyph(icon,new Rect(line.x+13,line.y+16,24,24),Cream);
            Text(new Rect(line.x+50,line.y+9,line.width-70,19),title,Face.System,14,Cream,true);
            Text(new Rect(line.x+50,line.y+32,line.width-69,33),detail,Face.System,13,Pale);
            Glyph(Icon.Forward,new Rect(line.xMax-23,line.center.y-7,13,13),Pale);
            return Hit(line);
        }

        void PhoneHeader(Rect r,string heading,string source,Icon icon)
        {
            var area=new Rect(r.x+18,r.y+45,r.width-36,79);
            Shape(new Rect(area.x,area.y+4,37,37),new Color(.84f,.90f,.93f),19);
            Glyph(icon,new Rect(area.x+8,area.y+12,21,21),PhoneBlue);
            Text(new Rect(area.x+49,area.y,r.width-100,29),heading,Face.System,22,PhoneInk,true);
            Text(new Rect(area.x+49,area.y+32,r.width-100,34),source,Face.System,13,PhoneMuted);
            Rule(area.x,area.yMax,area.width,PhoneLine);
        }

        // The conversation with the brother: the only message on the phone.
        void PhoneChat(Rect r)
        {
            PhoneHeader(r,"Wiadomości",BrotherName,Icon.Person);
            if(!BrotherArrived && !ending)
            {
                Text(new Rect(r.x+22,r.y+140,r.width-44,30),"Brak wiadomości",Face.System,15,PhoneMuted,false,TextAnchor.MiddleCenter);
                return;
            }
            // The messages scroll up under the header when they no longer fit (the ending adds two messages and buttons).
            float clipTop=r.y+130;
            var clip=new Rect(r.x,clipTop,r.width,Mathf.Max(0,r.yMax-clipTop));
            // During the close up only the upper part of the phone is on screen (see PhoneZoom).
            float shellTop=r.y-7, shellHeight=r.height+14;
            float visibleBottom=Mathf.Lerp(r.yMax,shellTop+shellHeight*zoomShown,Mathf.SmoothStep(0,1,phoneZoom));
            float overflow=Mathf.Max(0,chatBottom-(visibleBottom-12));
            if(Event.current.type==EventType.Repaint)chatOffset=Mathf.MoveTowards(chatOffset,overflow,Time.unscaledDeltaTime*500);
            GUI.BeginGroup(clip);
            try
            {
                var inner=new Rect(r.x-clip.x,r.y-clip.y-chatOffset,r.width,r.height);
                float bottom=ChatMessages(inner);
                chatBottom=bottom-inner.y+r.y;
            }
            finally { GUI.EndGroup(); }
        }

        float chatBottom, chatOffset;

        // The conversation with the brother; returns where it ends.
        float ChatMessages(Rect r)
        {
            float localWidth=r.width-46;
            Text(new Rect(r.x+12,r.y+136,r.width-24,24),"Dziś, "+BrotherTime,Face.System,13,PhoneMuted,false,TextAnchor.MiddleCenter);
            float height=Height(BrotherText,localWidth-59,Face.System,15)+25;
            var bubble=new Rect(r.x+19,r.y+168,localWidth-29,height);
            bool waiting=introStep==IntroStep.Arrived;
            bool over=bubble.Contains(Event.current.mousePosition);
            var fill=new Color(.90f,.93f,.945f);
            // While the intro waits for it, the unread message is marked and reacts to the pointer.
            if(waiting)
            {
                float pulse=.5f+.5f*AYSAccessibility.MotionWave(Time.unscaledTime*3.2f);
                Shape(new Rect(bubble.x-3,bubble.y-3,bubble.width+6,bubble.height+6),WithAlpha(PhoneBlue,.25f+.35f*pulse),12);
                if(over)fill=Color.Lerp(fill,PhoneBlue,.12f);
            }
            Shape(bubble,fill,10);
            Text(new Rect(bubble.x+12,bubble.y+9,bubble.width-33,bubble.height-12),BrotherText,Face.System,15,PhoneInk);
            if(waiting)
            {
                Text(new Rect(bubble.x,bubble.yMax+8,bubble.width,20),"Kliknij wiadomość, aby ją przeczytać",Face.System,12,PhoneMuted);
                if(Hit(bubble))ReadBrotherMessage();
            }
            else Text(new Rect(bubble.x,bubble.yMax+6,bubble.width,20),"Przeczytano",Face.System,12,PhoneMuted);
            float below=bubble.yMax+26;

            // The player's reply: first a pulsing button to send it, then the sent message.
            float replyWidth=localWidth-59;
            float replyHeight=Height(IntroReplyText,replyWidth-24,Face.System,15)+25;
            var reply=new Rect(r.xMax-19-replyWidth,below,replyWidth,replyHeight);
            if(introStep==IntroStep.Reply)
            {
                float pulse=.5f+.5f*AYSAccessibility.MotionWave(Time.unscaledTime*4f);
                Shape(new Rect(reply.x-4,reply.y-4,reply.width+8,reply.height+8),WithAlpha(PhoneBlue,.2f+.45f*pulse),13);
                bool overReply=reply.Contains(Event.current.mousePosition);
                Shape(reply,Color.Lerp(Color.Lerp(PhoneWhite,PhoneBlue,.15f),PhoneBlue,overReply?.55f:.3f*pulse),10);
                Text(new Rect(reply.x+12,reply.y+9,reply.width-24,reply.height-12),IntroReplyText,Face.System,15,overReply?Cream:PhoneInk);
                Text(new Rect(reply.x,reply.yMax+8,reply.width,20),"Kliknij, aby odpowiedzieć",Face.System,12,PhoneMuted,false,TextAnchor.UpperRight);
                if(Hit(reply))SendIntroReply();
                return reply.yMax+30;
            }
            if(introStep==IntroStep.Done)
            {
                Shape(reply,PhoneBlue,10);
                Text(new Rect(reply.x+12,reply.y+9,reply.width-24,reply.height-12),IntroReplyText,Face.System,15,Cream);
                Text(new Rect(reply.x,reply.yMax+6,reply.width,20),"Wysłano",Face.System,12,PhoneMuted,false,TextAnchor.UpperRight);
                below=reply.yMax+26;
            }
            return ending?EndingBubble(r,below,localWidth):below;
        }

        // The brother's last message, under the first one. Like in the intro it is read with a click; the game stays over.
        float EndingBubble(Rect r,float y,float localWidth)
        {
            float height=Height(BrotherEndText,localWidth-59,Face.System,15)+25;
            var bubble=new Rect(r.x+19,y,localWidth-29,height);
            var fill=new Color(.90f,.93f,.945f);
            if(!endingRead)
            {
                float pulse=.5f+.5f*AYSAccessibility.MotionWave(Time.unscaledTime*3.2f);
                Shape(new Rect(bubble.x-3,bubble.y-3,bubble.width+6,bubble.height+6),WithAlpha(PhoneBlue,.25f+.35f*pulse),12);
                if(bubble.Contains(Event.current.mousePosition))fill=Color.Lerp(fill,PhoneBlue,.12f);
            }
            Shape(bubble,fill,10);
            Text(new Rect(bubble.x+12,bubble.y+9,bubble.width-33,bubble.height-12),BrotherEndText,Face.System,15,PhoneInk);
            if(!endingRead)
            {
                Text(new Rect(bubble.x,bubble.yMax+8,bubble.width,20),"Kliknij wiadomość, aby ją przeczytać",Face.System,12,PhoneMuted);
                if(Hit(bubble))
                {
                    endingRead=true;
                    game.audioRig?.UiTick();
                }
            }
            else Text(new Rect(bubble.x,bubble.yMax+6,bubble.width,20),"Przeczytano",Face.System,12,PhoneMuted);
            if(!endingRead)return bubble.yMax+30;

            // The player answers the brother with one of three replies; the round report is written from that moment.
            float y2=bubble.yMax+26;
            float replyWidth=localWidth-59;
            if(endingAnswer<0)
            {
                Text(new Rect(r.x+19,y2,replyWidth,18),"Odpowiedz bratu:",Face.System,12,PhoneMuted,true);
                y2+=22;
                for(int i=0;i<EndingAnswers.Length;i++)
                {
                    float h=Height(EndingAnswers[i],replyWidth-24,Face.System,14)+14;
                    var option=new Rect(r.xMax-19-replyWidth,y2,replyWidth,h);
                    bool overOption=option.Contains(Event.current.mousePosition);
                    Shape(option,overOption?Color.Lerp(PhoneWhite,PhoneBlue,.22f):Color.Lerp(PhoneWhite,PhoneBlue,.08f),10);
                    Stroke(option,WithAlpha(PhoneBlue,.55f),1);
                    Text(new Rect(option.x+12,option.y+6,option.width-24,option.height-8),EndingAnswers[i],Face.System,14,PhoneInk);
                    if(Hit(option))
                    {
                        endingAnswer=i;
                        game.audioRig?.UiTick();
                        playReport=CreatePlayReport(game.RoundTime,i);
                    }
                    y2=option.yMax+6;
                }
                return y2;
            }
            float replyHeight=Height(EndingAnswers[endingAnswer],replyWidth-33,Face.System,15)+25;
            var reply=new Rect(r.xMax-19-replyWidth,y2,replyWidth,replyHeight);
            Shape(reply,PhoneBlue,10);
            Text(new Rect(reply.x+12,reply.y+9,reply.width-24,reply.height-12),EndingAnswers[endingAnswer],Face.System,15,Cream);
            Text(new Rect(reply.x,reply.yMax+6,reply.width,20),"Wysłano",Face.System,12,PhoneMuted,false,TextAnchor.UpperRight);

            // The round summary is in the HTML report; this opens it in the browser.
            float buttonsTop=reply.yMax+34;
            if(playReport?.file!=null)
            {
                // Bright and pulsing, so the summary is the first thing the player notices.
                var open=new Rect(r.center.x-110,buttonsTop,220,46);
                bool overOpen=open.Contains(Event.current.mousePosition);
                var summaryColor=EndOrange;
                float pulse=.5f+.5f*AYSAccessibility.MotionWave(Time.unscaledTime*3.2f);
                Shape(new Rect(open.x-4,open.y-4,open.width+8,open.height+8),WithAlpha(summaryColor,.25f+.35f*pulse),14);
                Shape(open,overOpen?Color.Lerp(summaryColor,Color.white,.2f):summaryColor,11);
                Text(open,"Podsumowanie rozgrywki",Face.System,16,EndInk,true,TextAnchor.MiddleCenter);
                if(Hit(open))
                {
                    game.audioRig?.UiTick();
                    Application.OpenURL(new Uri(playReport.file).AbsoluteUri);
                }
                buttonsTop=open.yMax+14;
            }

            // The game is over; the only way on is to start it again.
            var restart=new Rect(r.center.x-90,buttonsTop,180,40);
            bool over=restart.Contains(Event.current.mousePosition);
            Shape(restart,over?Color.Lerp(PhoneBlue,Cream,.15f):PhoneBlue,10);
            Text(restart,"Zagraj od nowa",Face.System,15,Cream,true,TextAnchor.MiddleCenter);
            if(Hit(restart))
            {
                game.audioRig?.UiTick();
                game.RequestRestart();
            }
            return restart.yMax;
        }

        void PhoneSocial(Rect r)
        {
            UpdateAnimations();
            DrawFeed(new Rect(r.x+5,r.y+32,r.width-10,r.height-75));
        }

        void ReturnToPhoneFeed()
        {
            CurrentlySelectedUser=null;
            UserScroll=Vector2.zero;
        }

        void UpdateAnimations()
        {
            HeartAnim.UpdateAnim();
            TimeAnim.UpdateAnim();
            LogoAnim.UpdateAnim();
            ContentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = AYSAccessibility.FontSize(14),
                wordWrap = true,
                richText = true
            };

            CreatorStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = AYSAccessibility.FontSize(15),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            NameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = AYSAccessibility.FontSize(24),
                wordWrap = true
            };

            DescriptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = AYSAccessibility.FontSize(14),
                wordWrap = true
            };

            FollowersStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = AYSAccessibility.FontSize(16),
                fontStyle = FontStyle.Bold
            };
            BackButtonStyle = new GUIStyle(GUI.skin.button);
            BackButtonStyle.fontSize = AYSAccessibility.FontSize(14);
            BackButtonStyle.fontStyle = FontStyle.Bold;
            BackButtonStyle.normal.textColor = Color.white;
            BackButtonStyle.padding = new RectOffset(14, 14, 8, 8);
            BackButtonStyle.border = new RectOffset(6, 6, 6, 6);

            Color Grey = new Color(0.3f, 0.3f, 0.3f);

            // NameStyle.hover.textColor = new Color(0.5f, 0.5f, 0.5f);
            CreatorStyle.hover.textColor = Grey;
            ContentStyle.hover.textColor = Grey;

            NameStyle.normal.textColor = new Color(0, 0, 0);
            NameStyle.hover.textColor = new Color(0, 0, 0);
            // DescriptionStyle.hover.textColor = new Color(0.5f, 0.5f, 0.5f);
            DescriptionStyle.normal.textColor = new Color(0, 0, 0);
            DescriptionStyle.hover.textColor = new Color(0, 0, 0);
            // FollowersStyle.hover.textColor = new Color(0.5f, 0.5f, 0.5f);
            FollowersStyle.normal.textColor = new Color(0, 0, 0);
            FollowersStyle.hover.textColor = new Color(0, 0, 0);
            ConfigureFeedStyles();
        }

        void ConfigureFeedStyles()
        {
            var ink = AYSAccessibility.ContrastColor(PhoneInk,text:true);
            var blue = AYSAccessibility.ContrastColor(PhoneBlue,text:true);
            ContentStyle.normal.textColor = CreatorStyle.normal.textColor = NameStyle.normal.textColor = ink;
            ContentStyle.hover.textColor = CreatorStyle.hover.textColor = NameStyle.hover.textColor = blue;
            DescriptionStyle.normal.textColor = AYSAccessibility.ContrastColor(PhoneMuted,text:true);
            DescriptionStyle.hover.textColor = blue;
            FollowersStyle.normal.textColor = blue;
            FollowersStyle.hover.textColor = ink;
        }


        const float PostMetadataIconSize = 30;

        class PostRect
        {
            public Rect FullPostRect;
            public Rect UserRect;
            public Rect TimeRect;
            public Rect LikesRect;
            public Rect ContentRect;
            public Rect SeparatorRect;
            public List<Rect> CommentAuthorRects;
            public List<Rect> CommentRects;
            public List<Rect> CommentLineRects;
        }

        class UserProfileRect
        {
            public Rect BackgroundRect;
            public Rect ImageRect;
            public Rect NameRect;
            public Rect DescriptionRect;
            public Rect FollowersRect;
        }

        // Divider above the first post the player has not seen yet (newFrom); the feed is oldest first.
        const float NewPostsDividerHeight = 34;
        Rect newPostsDivider;
        int feedSeenFrame = -1, feedSeenCount;

        float CalcAllPostsHeight(PostSO[] Posts, Vector2 StartingPosition, float Width, out List<PostRect> PostsRects, int newFrom = -1)
        {
            float OutAllPostsHeight = 0;
            const float IntervalBetweenPosts = 24;
            const float IntervalBetweenContentAndCreator = 12;
            const float IntervalBetweenMetadataAndContent = 8;
            const float MetadataHeight = PostMetadataIconSize + 3;
            const float PostPadding = 16;
            const float LeftCommentPadding = 16;
            const float MetadataGap = 4;

            PostsRects = new List<PostRect>();

            for (int i = 0; i < Posts.Length; i++)
            {
                PostSO Post = Posts[i];
                PostRect CurrentPostRect = new PostRect();

                if (i == newFrom && newFrom > 0)
                {
                    newPostsDivider = new Rect(
                        StartingPosition.x,
                        StartingPosition.y + OutAllPostsHeight - IntervalBetweenPosts * 0.5f,
                        Width,
                        NewPostsDividerHeight);

                    OutAllPostsHeight += NewPostsDividerHeight;
                }

                float CardHeight = PostPadding * 2;

                float CreatorHeight = CreatorStyle.CalcHeight(
                    new GUIContent(Post.Account.nick),
                    Width - PostPadding * 2);

                float ContentHeight = ContentStyle.CalcHeight(
                    new GUIContent(Post.text),
                    Width - PostPadding * 2);

                CurrentPostRect.UserRect = new Rect(
                    StartingPosition.x + PostPadding + 10.0f,
                    StartingPosition.y + OutAllPostsHeight + PostPadding,
                    Width - PostPadding * 2,
                    CreatorHeight);

                float metadataY = CurrentPostRect.UserRect.yMax + MetadataGap;

                CurrentPostRect.TimeRect = new Rect(
                    CurrentPostRect.UserRect.x,
                    metadataY,
                    PostMetadataIconSize + 77,
                    MetadataHeight);

                CurrentPostRect.LikesRect = new Rect(
                    CurrentPostRect.TimeRect.xMax + 8,
                    metadataY,
                    PostMetadataIconSize + 67,
                    MetadataHeight);

                float contentY = metadataY + MetadataHeight + IntervalBetweenMetadataAndContent;

                CardHeight += CreatorHeight
                    + MetadataGap
                    + MetadataHeight
                    + IntervalBetweenMetadataAndContent
                    + ContentHeight;

                if (Post.GetDisplayComments())
                {
                    CurrentPostRect.CommentAuthorRects = new List<Rect>();
                    CurrentPostRect.CommentRects = new List<Rect>();
                    CurrentPostRect.CommentLineRects = new List<Rect>();

                    float YCursor = contentY + IntervalBetweenContentAndCreator + ContentHeight;

                    for (int j = 0; j < Post.Comments.Length; j++)
                    {
                        float commentAuthorHeight = ContentStyle.CalcHeight(
                            new GUIContent(Post.Comments[j].Account.nick),
                            Width - PostPadding * 2 - LeftCommentPadding);

                        CurrentPostRect.CommentLineRects.Add(
                            new Rect(
                                StartingPosition.x + PostPadding,
                                YCursor + commentAuthorHeight * 0.5f - 1.5f,
                                LeftCommentPadding - 2,
                                3));

                        CurrentPostRect.CommentAuthorRects.Add(
                            new Rect(
                                StartingPosition.x + PostPadding + LeftCommentPadding,
                                YCursor,
                                Width - PostPadding * 2,
                                commentAuthorHeight));

                        CardHeight += commentAuthorHeight;
                        YCursor += commentAuthorHeight;

                        float commentHeight = ContentStyle.CalcHeight(
                            new GUIContent(Post.Comments[j].text),
                            Width - PostPadding * 2 - LeftCommentPadding);

                        CurrentPostRect.CommentRects.Add(
                            new Rect(
                                StartingPosition.x + PostPadding + LeftCommentPadding,
                                YCursor,
                                Width - PostPadding * 2 - LeftCommentPadding,
                                commentHeight));

                        CardHeight += commentHeight;
                        YCursor += commentHeight;
                    }

                    CardHeight += 32;
                }

                CurrentPostRect.ContentRect = new Rect(
                    StartingPosition.x + PostPadding,
                    contentY,
                    Width - PostPadding * 2,
                    ContentHeight);

                CurrentPostRect.SeparatorRect = new Rect(
                    StartingPosition.x,
                    StartingPosition.y + OutAllPostsHeight + CardHeight + IntervalBetweenPosts * 0.5f,
                    Width,
                    1);

                OutAllPostsHeight += CardHeight + IntervalBetweenPosts;

                CurrentPostRect.FullPostRect = new Rect(
                    0,
                    CurrentPostRect.UserRect.y - PostPadding,
                    Width,
                    CardHeight);

                PostsRects.Add(CurrentPostRect);
            }

            return OutAllPostsHeight;
        }

        float CalcUserProfileHeight(AccountSO User, Vector2 StartingPosition, float Width, out UserProfileRect ProfileRects)
        {
            ProfileRects = new UserProfileRect();

            const float ImageSize = 32f;
            const float Padding = 16f;
            const float LineY = 32f;

            float NameHeight = NameStyle.CalcHeight(new GUIContent(User.fullName), Width - Padding * 2);
            float DescriptionHeight = DescriptionStyle.CalcHeight(new GUIContent(User.description), Width - Padding * 2);
            float FollowersHeight = FollowersStyle.CalcHeight(new GUIContent(User.followers.ToString("N0") + " Followers"), Width - Padding * 2);

            ProfileRects.BackgroundRect = new Rect(StartingPosition.x, StartingPosition.y, Width, LineY);
            ProfileRects.ImageRect = new Rect(StartingPosition.x + Padding, StartingPosition.y + 16f, ImageSize, ImageSize);

            float CurrentY = StartingPosition.y + ImageSize + 32;

            ProfileRects.NameRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - Padding * 2, NameHeight);
            CurrentY += NameHeight + 8;

            ProfileRects.DescriptionRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - Padding * 2, DescriptionHeight);
            CurrentY += DescriptionHeight + 8;

            ProfileRects.FollowersRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - Padding * 2, FollowersHeight);
            CurrentY += FollowersHeight + Padding;

            return CurrentY - StartingPosition.y;
        }


        void DrawPosts(PostSO[] Posts, List<PostRect> PostRects, float ContentWidth, int newFrom = -1)
        {
            for (int i = 0; i < Posts.Length; i++)
            {
                PostSO Post = Posts[i];
                PostRect postRect = PostRects[i];

                if (i == newFrom && newFrom > 0)
                {
                    var line = new Rect(newPostsDivider.x + 12, newPostsDivider.center.y, newPostsDivider.width - 24, 2);
                    Fill(line, PhoneBlue);

                    var label = new Rect(newPostsDivider.center.x - 58, newPostsDivider.center.y - 11, 116, 22);
                    Shape(label, PhoneBlue, 11);
                    Text(label, "Nowe posty", Face.System, 12, Cream, true, TextAnchor.MiddleCenter);
                }

                Shape(
                    new Rect(
                        postRect.FullPostRect.x + 2,
                        postRect.FullPostRect.y + 4,
                        postRect.FullPostRect.width,
                        postRect.FullPostRect.height),
                    WithAlpha(PhoneInk, .10f),
                    9);

                Shape(
                    postRect.FullPostRect,
                    WithAlpha(PhoneWhite, .96f),
                    9);

                Stroke(
                    postRect.FullPostRect,
                    WithAlpha(PhoneBlue, .16f),
                    1);

                var accent = new Rect(
                    postRect.FullPostRect.x,
                    postRect.FullPostRect.y + 9,
                    4,
                    postRect.FullPostRect.height - 18);
                Fill(accent, WithAlpha(PhoneBlue, .78f));

                var avatarRect = new Rect(
                    postRect.UserRect.x - 10f,
                    postRect.UserRect.y + 1,
                    5,
                    18);
                Shape(avatarRect, PhoneBlue, 2.5f);

                GUI.Label(postRect.UserRect, Post.Account.nick, CreatorStyle);

                if (Hit(postRect.UserRect))
                    CurrentlySelectedUser = Post.Account;

                DrawPostMetadata(Post, postRect);


                var blue = AYSAccessibility.ContrastColor(PhoneBlue,text:true);
                var accessibility = AYSAccessibility.Current;
                bool animate = !accessibility.reduceMotion && !accessibility.highContrast;
                ContentStyle.normal.textColor = !Post.GetVisited()
                    ? Color.Lerp(Color.black, Color.blue, .5f + .5f * Mathf.Sin(Time.time * 4f))
                    : PhoneInk;
                ContentStyle.hover.textColor = PhoneBlue;

                GUI.Label(postRect.ContentRect, Post.text, ContentStyle);

                if (Post.GetDisplayComments())
                {
                    for (int j = 0; j < Post.Comments.Length; j++)
                    {
                        Fill(postRect.CommentLineRects[j], PhoneLine);
                        GUI.Label(postRect.CommentAuthorRects[j], Post.Comments[j].Account.nick, CreatorStyle);

                        if (Hit(postRect.CommentAuthorRects[j]))
                            CurrentlySelectedUser = Post.Comments[j].Account;

                        GUI.Label(postRect.CommentRects[j], Post.Comments[j].text, ContentStyle);
                    }
                }

                if (Hit(postRect.ContentRect))
                {
                    Post.SetDisplayComments(!Post.GetDisplayComments());
                    Post.SetVisited(true);
                    if (Post.GetDisplayComments()) NoteCommentsOpened(Post);
                }

                if (i < Posts.Length - 1)
                    Fill(postRect.SeparatorRect, WithAlpha(PhoneLine, .75f));
            }
        }

        // Called every GUI pass: when the feed was on screen and no longer is, its posts become read.
        void FeedSeen()
        {
            if (feedSeenFrame < 0 || Time.frameCount - feedSeenFrame <= 1) return;
            game.MarkFeedRead(feedSeenCount);
            feedSeenFrame = -1;
        }

        void DrawFeed(Rect r)
        {
            const float LogoHeight = 40;

            Shape(r, WithAlpha(PhoneWhite, .98f), 10);
            Fill(new Rect(r.x, r.y, r.width, LogoHeight), WithAlpha(PhoneBlue, .10f));
            Fill(new Rect(r.x, r.y + LogoHeight - 2, r.width, 2), WithAlpha(PhoneBlue, .35f));
            
            GUI.DrawTexture(
                new Rect(r.x + 10, r.y + 4, r.width - 20, LogoHeight - 8),
                LogoAnim.CurrentImage,
                ScaleMode.ScaleToFit,
                true);

            r.y += LogoHeight;
            r.height -= LogoHeight;

            var feed = game.CurrentFeed;
            if (!feed || feed.Posts == null) return;

            float ContentWidth = r.width;
            bool DrawUserPanel = CurrentlySelectedUser != null;
            Rect ContentScrollBox = r;

            if (!DrawUserPanel)
            {
                List<PostRect> PostRects = new List<PostRect>();

                var posts = game.VisiblePosts;
                int newFrom = game.ReadPosts;
                feedSeenFrame = Time.frameCount;
                feedSeenCount = posts.Length;

                float AllPostsHeight = CalcAllPostsHeight(
                    posts,
                    new Vector2(0, 0),
                    ContentWidth,
                    out PostRects,
                    newFrom);

                SocialScroll = GUI.BeginScrollView(
                    ContentScrollBox,
                    SocialScroll,
                    new Rect(0, 0, ContentWidth, AllPostsHeight),
                    GUIStyle.none,
                    GUIStyle.none);

                DrawPosts(posts, PostRects, ContentWidth, newFrom);
                ObservePhoneSocial(posts, PostRects, ContentScrollBox, SocialScroll, null);

                GUI.EndScrollView();
            }
            else
            {
                Rect BackButtonRect = new Rect(
                    ContentScrollBox.x + 8,
                    ContentScrollBox.y + 8,
                    ContentWidth - 16,
                    32);

                Shape(
                    BackButtonRect,
                    WithAlpha(PhoneBlue, .12f),
                    8);

                Text(
                    new Rect(
                        BackButtonRect.x + 12,
                        BackButtonRect.y,
                        BackButtonRect.width - 24,
                        BackButtonRect.height),
                    "←  Wróć do kanału",
                    Face.System,
                    14,
                    PhoneBlue,
                    true,
                    TextAnchor.MiddleLeft);

                if (GUI.Button(BackButtonRect, GUIContent.none, GUIStyle.none))
                {
                    ReturnToPhoneFeed();
                    return;
                }

                ContentScrollBox.yMin = BackButtonRect.yMax + 8;

                List<PostSO> UserPosts = new List<PostSO>();
                foreach (PostSO Post in game.VisiblePosts)
                {
                    if (Post.Account == CurrentlySelectedUser)
                        UserPosts.Add(Post);
                }

                var profilePosts = UserPosts.ToArray();
                UserProfileRect ProfileRects;
                float ProfileHeight = CalcUserProfileHeight(
                    CurrentlySelectedUser,
                    Vector2.zero,
                    ContentWidth,
                    out ProfileRects);

                List<PostRect> PostRects = new List<PostRect>();
                float PostsHeight = CalcAllPostsHeight(
                    profilePosts,
                    new Vector2(0, ProfileHeight),
                    ContentWidth,
                    out PostRects);

                float TotalHeight = ProfileHeight + PostsHeight;

                UserScroll = GUI.BeginScrollView(
                    ContentScrollBox,
                    UserScroll,
                    new Rect(0, 0, ContentWidth, TotalHeight),
                    GUIStyle.none,
                    GUIStyle.none);

                DrawUserProfile(CurrentlySelectedUser, ProfileRects);
                DrawPosts(profilePosts, PostRects, ContentWidth);
                ObservePhoneSocial(
                    profilePosts,
                    PostRects,
                    ContentScrollBox,
                    UserScroll,
                    CurrentlySelectedUser);

                GUI.EndScrollView();
            }
        }

        void DrawUserProfile(AccountSO User, UserProfileRect ProfileRects)
        {
            Rect profilePanel = new Rect(
                ProfileRects.BackgroundRect.x,
                ProfileRects.BackgroundRect.y,
                ProfileRects.BackgroundRect.width,
                ProfileRects.FollowersRect.yMax + 16);

            Shape(profilePanel, WithAlpha(PhoneWhite, .96f), 10);
            Stroke(profilePanel, WithAlpha(PhoneBlue, .18f), 1);

            Fill(
                new Rect(
                    ProfileRects.BackgroundRect.x,
                    ProfileRects.BackgroundRect.y,
                    ProfileRects.BackgroundRect.width,
                    ProfileRects.BackgroundRect.height),
                WithAlpha(PhoneBlue, .10f));

            if (UserImage != null)
            {
                Shape(
                    new Rect(
                        ProfileRects.ImageRect.x - 3,
                        ProfileRects.ImageRect.y - 3,
                        ProfileRects.ImageRect.width + 6,
                        ProfileRects.ImageRect.height + 6),
                    WithAlpha(PhoneBlue, .22f),
                    (ProfileRects.ImageRect.width + 6) * .5f);

                Shape(
                    ProfileRects.ImageRect,
                    PhoneWhite,
                    ProfileRects.ImageRect.width * .5f);

                GUI.DrawTexture(
                    ProfileRects.ImageRect,
                    UserImage,
                    ScaleMode.ScaleToFit);
            }

            GUI.Label(ProfileRects.NameRect, User.fullName, NameStyle);
            GUI.Label(ProfileRects.DescriptionRect, User.description, DescriptionStyle);
            GUI.Label(
                ProfileRects.FollowersRect,
                User.followers.ToString("N0") + " obserwujących",
                FollowersStyle);
        }

        void DrawPostMetadata(PostSO Post, PostRect PostRect)
        {
            if (TimeAnim.CurrentImage != null)
            {
                GUI.DrawTexture(
                    new Rect(
                        PostRect.TimeRect.x,
                        PostRect.TimeRect.center.y - PostMetadataIconSize * .5f,
                        PostMetadataIconSize,
                        PostMetadataIconSize),
                    TimeAnim.CurrentImage,
                    ScaleMode.ScaleToFit,
                    true);
            }

            Text(
                new Rect(
                    PostRect.TimeRect.x + PostMetadataIconSize + 5,
                    PostRect.TimeRect.y,
                    PostRect.TimeRect.width - PostMetadataIconSize - 5,
                    PostRect.TimeRect.height),
                Post.timeAgo,
                Face.System,
                12,
                PhoneMuted,
                false,
                TextAnchor.MiddleLeft);

            if (HeartAnim.CurrentImage != null)
            {
                GUI.DrawTexture(
                    new Rect(
                        PostRect.LikesRect.x,
                        PostRect.LikesRect.center.y - PostMetadataIconSize * .5f,
                        PostMetadataIconSize,
                        PostMetadataIconSize),
                    HeartAnim.CurrentImage,
                    ScaleMode.ScaleToFit,
                    true);
            }

            Text(
                new Rect(
                    PostRect.LikesRect.x + PostMetadataIconSize + 5,
                    PostRect.LikesRect.y,
                    PostRect.LikesRect.width - PostMetadataIconSize - 5,
                    PostRect.LikesRect.height),
                Post.likes.ToString("N0"),
                Face.System,
                12,
                PhoneMuted,
                false,
                TextAnchor.MiddleLeft);
        }
    }
}
