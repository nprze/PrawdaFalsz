using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color PhoneWhite=new(.953f,.963f,.969f), PhoneInk=new(.085f,.134f,.174f);
        static readonly Color PhoneBlue=new(.122f,.335f,.447f), PhoneMuted=new(.29f,.36f,.42f);
        static readonly Color PhoneLine=new(.13f,.24f,.31f,.16f);
        static readonly string[] PhoneNames={"Wiadomości","Krąg","Tower Stack","Powiadomienia"};
        static readonly Icon[] PhoneIcons={Icon.Mail,Icon.Feed,Icon.Stack,Icon.Bell};
        static readonly Color[] AppColors={new(.147f,.305f,.38f),new(.25f,.31f,.43f),new(.19f,.34f,.32f),new(.32f,.28f,.36f)};
        // Opening of the game, played out on the phone: START GRY -> the brother's message arrives -> the player reads it.
        enum IntroStep { Start, Waiting, Arrived, Done }
        const string BrotherName="Brat", BrotherTime="18:53";
        const string BrotherText="Ej! Ogarniasz, że media podkręcają na maxa kolory temperatury, żeby nami manipulować?!? WTF";
        const float BrotherDelay=1.6f;
        // The brother's last message, which ends the game when the timer runs out (see AYSGame.EndGame).
        const string BrotherEndText="To jak z tymi mapami? To jest jakaś masakra, co?";
        bool ending, endingRead;
        IntroStep introStep;
        float introMessageAt;
        // The phone stays in the middle of the screen from the start of the game until it is put away for the first time.
        bool introPhone;
        float phoneCenter;
        // How far the phone is brought towards the camera during the intro (0 = normal size, 1 = close up).
        float phoneZoom;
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

        // logo        
        float LogoFrameTime;
        int LogoFrameCounter;
        Texture2D[] LogoFrames;
        Texture2D CurrentLogoImage;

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
            phonePage=PhonePage.Lock;
            phonePhotoStory=null;
            phoneScroll=Vector2.zero;
            introStep=IntroStep.Start;
            introPhone=true;
            phoneCenter=1;
            phoneZoom=1;
            ReturnToPhoneFeed();
            SocialScroll=Vector2.zero;
            ReleasePhoneGame();
            ending=false;
            endingRead=false;
        }

        // The time is up: the phone comes back to the middle of the screen, close up, with the brother's new message.
        internal void BeginEnding()
        {
            ending=true;
            endingRead=false;
            introPhone=true;
            phonePage=PhonePage.Lock;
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
            if(phonePage==PhonePage.Lock)return false;
            if(phonePage==PhonePage.Feed && CurrentlySelectedUser)
            {
                ReturnToPhoneFeed();
                game.audioRig?.UiTick();
                return true;
            }
            GoPhone(phonePage==PhonePage.Home?PhonePage.Lock:PhonePage.Home);
            return true;
        }
        Texture2D[] LoadGif(string path)
        {
            var frames = new List<Texture2D>();
            var delays = new List<float>();

            using (var decoder = new MG.GIF.Decoder(System.IO.File.ReadAllBytes(path)))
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
            LogoFrames = LoadGif("Assets/AreYouSure/Resources/Phone/logo.gif");
            UserImage = Resources.Load<Texture2D>("Phone/user");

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
                case 3:
                    GoPhone(PhonePage.Notifications);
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

        // Reading the brother's message ends the intro and gives the player all the other controls back.
        void ReadBrotherMessage()
        {
            if(introStep!=IntroStep.Arrived)return;
            introStep=IntroStep.Done;
            game.audioRig?.UiTick();
            game.FinishIntro();
        }

        internal void ReturnPhoneToLock()
        {
            introPhone=false;
            phonePage=PhonePage.Lock;
            phonePhotoStory=null;
            phoneScroll=Vector2.zero;
        }

        void Phone(Rect shell)
        {
            TickIntro();
            bool intro=game.IntroActive;
            var display=new Rect(shell.x+7,shell.y+7,shell.width-14,shell.height-14);
            bool system=phonePage is PhonePage.Lock or PhonePage.Home or PhonePage.Notifications;
            bool towerTheme=phonePage==PhonePage.TowerStack;
            var ui=PhoneFrame(shell,display,system,towerTheme);
            // During the intro the phone cannot be put away, so it has no close button.
            if(!intro && QuietButton(new Rect(shell.xMax+8,shell.y+3,37,35),"",Icon.Close,Cream,Petrol))
            {
                game.ExitStation();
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
                case PhonePage.Lock: PhoneLock(display); break;
                case PhonePage.Home: PhoneHome(display); break;
                case PhonePage.Notifications: PhoneNotifications(display); break;
                case PhonePage.Sms: PhoneChat(display); break;
                case PhonePage.Feed: PhoneSocial(display); break;
                case PhonePage.TowerStack: PhoneTowerStack(display); break;
            }

            // During the intro there is nowhere else to go, so the navigation bar has no buttons.
            if(phonePage!=PhonePage.Lock && !intro)
            {
                var back=new Rect(display.x+17,display.yMax-40,41,31);
                var home=new Rect(display.center.x-37,display.yMax-40,74,31);
                Color hover=WithAlpha(towerTheme?TowerText:system?Cream:PhoneBlue,.17f);
                if(QuietButton(back,"",Icon.Back,ui,hover))PhoneBack();
                if(QuietButton(home,"",Icon.Home,ui,hover,phonePage!=PhonePage.Home))GoPhone(PhonePage.Home);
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
                phoneRaise=Mathf.MoveTowards(phoneRaise,game.PhoneOpen?1:0,Time.unscaledDeltaTime*4.2f);
                // The first phone of the game is held in the middle; when it is put away it slides to its usual corner.
                phoneCenter=Mathf.MoveTowards(phoneCenter,introPhone&&game.PhoneOpen?1:0,Time.unscaledDeltaTime*4.2f);
                // The close up lasts until the brother's message has been read, then the phone eases back to normal size.
                phoneZoom=Mathf.MoveTowards(phoneZoom,game.IntroActive&&game.PhoneOpen?1:0,Time.unscaledDeltaTime*2.2f);
            }
            float height=Mathf.Min(h-79,641),width=height*.565f;
            float raised=(h-height-24)*.5f, lowered=h-PhonePeek;
            float x=Mathf.Lerp(w-width-54,(w-width)*.5f,Mathf.SmoothStep(0,1,phoneCenter));
            var shell=new Rect(x,Mathf.LerpUnclamped(lowered,raised,Mathf.SmoothStep(0,1,phoneRaise)),width,height);
            shell.position+=PostBuzz();
            return shell;
        }

        // GUI transform that brings the phone close to the camera during the intro: the upper part of the phone
        // (lock screen widget, message) fills the screen. Input goes through the same transform, so clicks still land.
        Matrix4x4 PhoneZoom(Rect shell,float w,float h)
        {
            float t=Mathf.SmoothStep(0,1,phoneZoom);
            if(t<.001f)return Matrix4x4.identity;
            // At the end of the game a little more of the phone is shown, so the restart button under the messages fits.
            float shown=ending?EndingZoomShown:PhoneZoomShown;
            float scale=Mathf.Lerp(1,Mathf.Max(1,h/(shell.height*shown)),t);
            var pivot=new Vector2(shell.center.x,shell.y+shell.height*shown*.5f);
            var target=Vector2.Lerp(pivot,new Vector2(w*.5f,h*.5f),t);
            return Matrix4x4.Translate(target)*Matrix4x4.Scale(new Vector3(scale,scale,1))*Matrix4x4.Translate(-pivot);
        }

        // A new feed post makes the phone buzz: a strong shake while it is put away, a light one while it is in use.
        const float BuzzTime=.6f, FlashTime=.9f;
        Vector2 PostBuzz()
        {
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
            float age=Time.unscaledTime-game.LastPostAt;
            if(age<0||age>FlashTime||phoneRaise>.01f)return;
            float glow=age<.08f?age/.08f:1-(age-.08f)/(FlashTime-.08f);
            Shape(display,WithAlpha(Cream,.55f*glow),17);
        }

        Color PhoneFrame(Rect shell,Rect display,bool system,bool towerTheme=false)
        {
            Shape(new Rect(shell.x+5,shell.y+7,shell.width,shell.height),new Color(.01f,.019f,.025f,.61f),25);
            Shape(shell,new Color(.052f,.085f,.108f),24);
            Shape(display,towerTheme?TowerSurface:system?PhoneInk:PhoneWhite,17);
            if(system)
            {
                if(!phoneBackdrop)phoneBackdrop=Resources.Load<Texture2D>("AYS07/PhoneWallpaper");
                if(phoneBackdrop)GUI.DrawTexture(new Rect(display.x+2,display.y+14,display.width-4,display.height-28),phoneBackdrop,ScaleMode.StretchToFill);
            }
            var ui=towerTheme?TowerText:system?Cream:PhoneInk;
            Shape(new Rect(display.center.x-33,display.y+7,66,8),new Color(.039f,.055f,.066f),5);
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
            Text(new Rect(display.x,display.y+34,display.width,40),TimerText,Face.System,30,Cream,true,TextAnchor.MiddleCenter);
            PostFlash(display);
            if(showHints&&phoneRaise<.01f)Key(new Rect(shell.x-66,shell.y+12,57,22),"Spacja",Cream);
        }

        void PhoneLock(Rect r)
        {
            Text(new Rect(r.x+15,r.y+62,r.width-30,39),"5 grudnia",Face.System,22,Cream,false,TextAnchor.MiddleCenter);
            Text(new Rect(r.x+10,r.y+93,r.width-20,99),"18:53",Face.System,69,Cream,true,TextAnchor.MiddleCenter);
            var panel=new Rect(r.x+18,r.y+213,r.width-36,65);
            if(ending)
            {
                LockWidget(panel,Icon.Mail,BrotherName,BrotherEndText,!endingRead);
                if(Hit(panel))OpenBrotherChat();
            }
            else switch(introStep)
            {
                // The widget that normally holds notifications starts the game; it is the only thing that can be pressed.
                case IntroStep.Start:
                    LockWidget(panel,Icon.Forward,"START GRY","Kliknij, aby zacząć",true);
                    if(Hit(panel))StartIntro();
                    break;
                case IntroStep.Waiting:
                    break;
                case IntroStep.Arrived:
                    LockWidget(panel,Icon.Mail,BrotherName,BrotherText,true);
                    if(Hit(panel))OpenBrotherChat();
                    break;
                default:
                    int newPosts=game.NewPostsSinceFeedOpened;
                    LockWidget(panel,Icon.Bell,"Powiadomienia",newPosts>0?$"{FeedAppName}: {NewPostsText(newPosts)}":"Brak nowych powiadomień",false);
                    if(Hit(panel))GoPhone(PhonePage.Notifications);
                    break;
            }
            if(!game.IntroActive)
            {
                var unlock=new Rect(r.center.x-82,r.yMax-89,164,43);
                Shape(unlock,WithAlpha(PhoneInk,.78f),8);
                if(QuietButton(unlock,"Odblokuj",Icon.Home,Cream,PhoneBlue))GoPhone(PhonePage.Home);
            }
            Shape(new Rect(r.center.x-32,r.yMax-8,64,3),WithAlpha(Cream,.66f),1.5f);
        }

        void LockWidget(Rect panel,Icon icon,string title,string detail,bool highlight)
        {
            bool over=panel.Contains(Event.current.mousePosition);
            var fill=new Color(.08f,.116f,.159f,.83f);
            if(highlight)fill=Color.Lerp(fill,PhoneBlue,.55f+.25f*Mathf.Sin(Time.unscaledTime*3.2f));
            Shape(panel,over?Color.Lerp(fill,Cream,.12f):fill,8);
            Glyph(icon,new Rect(panel.x+13,panel.y+19,24,24),Cream);
            Text(new Rect(panel.x+49,panel.y+12,panel.width-57,21),title,Face.System,17,Cream,true);
            Text(new Rect(panel.x+49,panel.y+35,panel.width-57,21),detail,Face.System,13,Pale);
        }

        void PhoneHome(Rect r)
        {
            Text(new Rect(r.x+25,r.y+70,r.width-50,25),"5 grudnia",Face.System,16,Pale,true);
            Text(new Rect(r.x+25,r.y+96,r.width-50,75),"18:53",Face.System,57,Cream);
            float bottom=r.yMax-218,width=(r.width-46)*.5f;
            for(int i=0;i<4;i++)
            {
                var cell=new Rect(r.x+20+(i%2)*(width+6),bottom+i/2*78,width,74);
                var tile=new Rect(cell.center.x-23,cell.y+2,46,46);
                Shape(tile,cell.Contains(Event.current.mousePosition)?Color.Lerp(AppColors[i],Cream,.15f):AppColors[i],10);
                Glyph(PhoneIcons[i],new Rect(tile.x+10,tile.y+10,26,26),Cream);
                Text(new Rect(cell.x,cell.y+51,width,20),PhoneNames[i],Face.System,14,Cream,true,TextAnchor.MiddleCenter);
                if(i==0&&BrotherArrived&&!BrotherRead)Shape(new Rect(tile.xMax-10,tile.y+3,7,7),new Color(.96f,.71f,.4f),3.5f);
                if(i==3)CountBadge(tile,NotificationCount);
                if(Hit(cell))OpenPhoneApp(i);
            }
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
            Text(new Rect(r.x+22,r.y+64,r.width-44,46),"Powiadomienia",Face.System,26,Cream,true);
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
            if(y==r.y+132)Text(new Rect(r.x+22,y,r.width-44,30),"Brak powiadomień",Face.System,15,Pale);
        }

        bool NotificationLine(Rect line,Icon icon,string title,string detail)
        {
            Shape(line,line.Contains(Event.current.mousePosition)?new Color(.22f,.30f,.39f,.94f):new Color(.10f,.16f,.23f,.90f),7);
            Glyph(icon,new Rect(line.x+13,line.y+16,24,24),Cream);
            Text(new Rect(line.x+50,line.y+9,line.width-70,19),title,Face.System,14,Cream,true);
            Text(new Rect(line.x+50,line.y+32,line.width-69,33),detail,Face.System,ReaderSize(13),Pale);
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
            float localWidth=r.width-46;
            Text(new Rect(r.x+12,r.y+136,r.width-24,24),"Dziś, "+BrotherTime,Face.System,13,PhoneMuted,false,TextAnchor.MiddleCenter);
            float height=Height(BrotherText,localWidth-59,Face.System,ReaderSize(15))+25;
            var bubble=new Rect(r.x+19,r.y+168,localWidth-29,height);
            bool waiting=introStep==IntroStep.Arrived;
            bool over=bubble.Contains(Event.current.mousePosition);
            var fill=new Color(.90f,.93f,.945f);
            // While the intro waits for it, the unread message is marked and reacts to the pointer.
            if(waiting)
            {
                float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*3.2f);
                Shape(new Rect(bubble.x-3,bubble.y-3,bubble.width+6,bubble.height+6),WithAlpha(PhoneBlue,.25f+.35f*pulse),12);
                if(over)fill=Color.Lerp(fill,PhoneBlue,.12f);
            }
            Shape(bubble,fill,10);
            Text(new Rect(bubble.x+12,bubble.y+9,bubble.width-33,bubble.height-12),BrotherText,Face.System,ReaderSize(15),PhoneInk);
            if(waiting)
            {
                Text(new Rect(bubble.x,bubble.yMax+8,bubble.width,20),"Kliknij wiadomość, aby ją przeczytać",Face.System,12,PhoneMuted);
                if(Hit(bubble))ReadBrotherMessage();
            }
            else if(!ending)Text(new Rect(bubble.x,bubble.yMax+6,bubble.width,20),"Przeczytano",Face.System,12,PhoneMuted);
            if(ending)EndingBubble(r,bubble.yMax+16,localWidth);
        }

        // The brother's last message, under the first one. Like in the intro it is read with a click; the game stays over.
        void EndingBubble(Rect r,float y,float localWidth)
        {
            float height=Height(BrotherEndText,localWidth-59,Face.System,ReaderSize(15))+25;
            var bubble=new Rect(r.x+19,y,localWidth-29,height);
            var fill=new Color(.90f,.93f,.945f);
            if(!endingRead)
            {
                float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*3.2f);
                Shape(new Rect(bubble.x-3,bubble.y-3,bubble.width+6,bubble.height+6),WithAlpha(PhoneBlue,.25f+.35f*pulse),12);
                if(bubble.Contains(Event.current.mousePosition))fill=Color.Lerp(fill,PhoneBlue,.12f);
            }
            Shape(bubble,fill,10);
            Text(new Rect(bubble.x+12,bubble.y+9,bubble.width-33,bubble.height-12),BrotherEndText,Face.System,ReaderSize(15),PhoneInk);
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

            // The game is over; the only way on is to start it again.
            var restart=new Rect(r.center.x-90,bubble.yMax+34,180,40);
            bool over=restart.Contains(Event.current.mousePosition);
            Shape(restart,over?Color.Lerp(PhoneBlue,Cream,.15f):PhoneBlue,10);
            Text(restart,"Zagraj od nowa",Face.System,15,Cream,true,TextAnchor.MiddleCenter);
            if(Hit(restart))
            {
                game.audioRig?.UiTick();
                game.RequestRestart();
            }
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
            if (LogoFrames == null || LogoFrames.Length == 0) return;

            LogoFrameTime += Time.deltaTime;

            if (LogoFrameTime >= 0.08f)
            {
                LogoFrameTime = 0f;
                LogoFrameCounter = (LogoFrameCounter + 1) % LogoFrames.Length;

            }

            CurrentLogoImage = LogoFrames[LogoFrameCounter];
            ContentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true,
                richText = true
            };

            CreatorStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            NameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
            };

            DescriptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true
            };

            FollowersStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };
            BackButtonStyle = new GUIStyle(GUI.skin.button);
            BackButtonStyle.fontSize = 14;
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
            ContentStyle.normal.textColor = PhoneInk;
            ContentStyle.hover.textColor = PhoneBlue;

            CreatorStyle.normal.textColor = PhoneInk;
            CreatorStyle.hover.textColor = PhoneBlue;

            NameStyle.normal.textColor = PhoneInk;
            NameStyle.hover.textColor = PhoneBlue;

            DescriptionStyle.normal.textColor = PhoneMuted;
            DescriptionStyle.hover.textColor = PhoneBlue;

            FollowersStyle.normal.textColor = PhoneBlue;
            FollowersStyle.hover.textColor = PhoneInk;
        }

        class PostRect
        {
            public Rect FullPostRect;
            public Rect UserRect;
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
            const float IntervalBetweenCommentsAndContent = 12;
            const float PostPadding = 16;
            const float LeftCommentPadding = 16;
            PostsRects = new List<PostRect>();

            for (int i = 0; i < Posts.Length; i++)
            {
                PostSO Post = Posts[i];
                PostRect CurrentPostRect = new PostRect();
                if (i == newFrom && newFrom > 0)
                {
                    newPostsDivider = new Rect(StartingPosition.x, StartingPosition.y + OutAllPostsHeight - IntervalBetweenPosts * 0.5f, Width, NewPostsDividerHeight);
                    OutAllPostsHeight += NewPostsDividerHeight;
                }

                float CardHeight = PostPadding * 2;

                float CreatorHeight = CreatorStyle.CalcHeight(new GUIContent(Post.Account.nick), Width - (PostPadding * 2));
                float ContentHeight = ContentStyle.CalcHeight(new GUIContent(Post.text), Width - (PostPadding * 2));

                CurrentPostRect.UserRect = new Rect(StartingPosition.x + PostPadding + 10.0f, StartingPosition.y + OutAllPostsHeight + PostPadding, Width - (PostPadding * 2), CreatorHeight);
                CardHeight += CreatorHeight + IntervalBetweenContentAndCreator + ContentHeight;

                if (Post.GetDisplayComments())
                {
                    CurrentPostRect.CommentAuthorRects = new List<Rect>();
                    CurrentPostRect.CommentRects = new List<Rect>();
                    CurrentPostRect.CommentLineRects = new List<Rect>();
                    float YCursor = CurrentPostRect.UserRect.y + CreatorHeight + IntervalBetweenContentAndCreator + ContentHeight + IntervalBetweenCommentsAndContent;
                    for (int j = 0; j < Post.Comments.Length; j++)
                    {
                        float commentAuthorHeight = ContentStyle.CalcHeight(new GUIContent(Post.Comments[j].Account.nick), Width - (PostPadding * 2) - LeftCommentPadding);
                        CurrentPostRect.CommentLineRects.Add(new Rect(StartingPosition.x + PostPadding, YCursor + commentAuthorHeight * 0.5f - 1.5f, LeftCommentPadding - 2, 3));

                        CurrentPostRect.CommentAuthorRects.Add(new Rect(StartingPosition.x + PostPadding + LeftCommentPadding, YCursor, Width - (PostPadding * 2), commentAuthorHeight));
                        CardHeight += commentAuthorHeight;
                        YCursor += commentAuthorHeight;

                        float commentHeight = ContentStyle.CalcHeight(new GUIContent(Post.Comments[j].text), Width - (PostPadding * 2) - LeftCommentPadding);
                        CurrentPostRect.CommentRects.Add(new Rect(StartingPosition.x + PostPadding + LeftCommentPadding, YCursor, Width - (PostPadding * 2) - LeftCommentPadding, commentHeight));
                        CardHeight += commentHeight;
                        YCursor += commentHeight;
                    }
                    CardHeight += 32;
                }

                CurrentPostRect.ContentRect = new Rect(StartingPosition.x + PostPadding, CurrentPostRect.UserRect.y + CreatorHeight + IntervalBetweenContentAndCreator, Width - (PostPadding * 2), ContentHeight);

                CurrentPostRect.SeparatorRect = new Rect(StartingPosition.x, StartingPosition.y + OutAllPostsHeight + CardHeight + (IntervalBetweenPosts * 0.5f), Width, 1);

                OutAllPostsHeight += CardHeight + IntervalBetweenPosts;

                CurrentPostRect.FullPostRect = new Rect(
                    0,
                    CurrentPostRect.UserRect.y - 16,
                    Width,
                    CardHeight
                    );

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
            CreatorStyle.normal.textColor = PhoneInk;
            CreatorStyle.hover.textColor = PhoneBlue;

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

                ContentStyle.normal.textColor = !Post.GetVisited()
                    ? WithAlpha(PhoneBlue, .55f + .45f * Mathf.Sin(Time.time * 4f))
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

            if (CurrentLogoImage != null)
                GUI.DrawTexture(
                    new Rect(r.x + 10, r.y + 4, r.width - 20, LogoHeight - 8),
                    CurrentLogoImage,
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
    }
}
