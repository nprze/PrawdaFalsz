using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color PhoneWhite=new(.953f,.963f,.969f), PhoneInk=new(.085f,.134f,.174f);
        static readonly Color PhoneBlue=new(.122f,.335f,.447f), PhoneMuted=new(.29f,.36f,.42f);
        static readonly Color PhoneLine=new(.13f,.24f,.31f,.16f), PhoneMark=new(.98f,.80f,.37f);
        static readonly string[] PhoneNames={"Wiadomości","Krąg","Połączenia","Powiadomienia"};
        static readonly Icon[] PhoneIcons={Icon.Mail,Icon.Feed,Icon.Phone,Icon.Bell};
        static readonly Color[] AppColors={new(.147f,.305f,.38f),new(.25f,.31f,.43f),new(.19f,.34f,.32f),new(.32f,.28f,.36f)};
        readonly bool[] phoneSeen=new bool[3];
        readonly HashSet<string> replied=new();
        internal bool HasSentReply=>replied.Count>0;
        ScenarioRound phoneRound;
        bool incomingConnected;
        float sendTime;
        float phoneRaise;
        int phoneRaiseFrame=-1;
        const float PhonePeek=112;

        void GoPhone(PhonePage page)
        {
            phonePage=page;
            ChangedView();
        }

        void OpenPhoneApp(int id)
        {
            if(id==3) { GoPhone(PhonePage.Notifications); return; }
            phoneSeen[id]=true;
            game.SelectChannel(id);
            incomingConnected=false;
            GoPhone(id==0?PhonePage.Sms:id==1?PhonePage.Feed:PhonePage.Incoming);
        }

        void Phone(float w,float h,Story story)
        {
            if(phoneRound!=game.Round)
            {
                phoneRound=game.Round;
                Array.Clear(phoneSeen,0,phoneSeen.Length);
                replied.Clear();
                incomingConnected=false;
            }
            var shell=PhoneShell(w,h);
            var display=new Rect(shell.x+7,shell.y+7,shell.width-14,shell.height-14);
            bool system=phonePage is PhonePage.Lock or PhonePage.Home or PhonePage.Notifications||
                        phonePage==PhonePage.Incoming&&!incomingConnected;
            var ui=PhoneFrame(shell,display,system);
            if(QuietButton(new Rect(shell.xMax+8,shell.y+3,37,35),"",Icon.Close,Cream,Petrol))game.ExitStation();

            switch(phonePage)
            {
                case PhonePage.Lock: PhoneLock(display); break;
                case PhonePage.Home: PhoneHome(display); break;
                case PhonePage.Notifications: PhoneNotifications(display); break;
                case PhonePage.Sms: PhoneSms(display,story); break;
                case PhonePage.Feed: PhoneSocial(display); break;
                case PhonePage.Profile: PhoneProfile(display,story); break;
                case PhonePage.Incoming: PhoneIncoming(display,story); break;
            }

            if(phonePage!=PhonePage.Lock)
            {
                var back=new Rect(display.x+17,display.yMax-40,41,31);
                var home=new Rect(display.center.x-37,display.yMax-40,74,31);
                Color hover=WithAlpha(system?Cream:PhoneBlue,.17f);
                if(QuietButton(back,"",Icon.Back,ui,hover))DeviceBack();
                if(QuietButton(home,"",Icon.Home,ui,hover,phonePage!=PhonePage.Home))GoPhone(PhonePage.Home);
                Shape(new Rect(display.center.x-32,display.yMax-7,64,3),WithAlpha(ui,.47f),1.5f);
            }
            StageEntrance(new Rect(display.x+5,display.y+33,display.width-10,display.height-80));
        }

        // Raise amount eased towards 1 while the phone is in use and towards 0 when it is put away.
        Rect PhoneShell(float w,float h)
        {
            if(phoneRaiseFrame!=Time.frameCount)
            {
                phoneRaiseFrame=Time.frameCount;
                phoneRaise=Mathf.MoveTowards(phoneRaise,game.PhoneOpen?1:0,Time.unscaledDeltaTime*4.2f);
            }
            float height=Mathf.Min(h-79,641),width=height*.565f;
            float raised=(h-height-24)*.5f, lowered=h-PhonePeek;
            return new Rect(w-width-54,Mathf.LerpUnclamped(lowered,raised,Mathf.SmoothStep(0,1,phoneRaise)),width,height);
        }

        Color PhoneFrame(Rect shell,Rect display,bool system)
        {
            Shape(new Rect(shell.x+5,shell.y+7,shell.width,shell.height),new Color(.01f,.019f,.025f,.61f),25);
            Shape(shell,new Color(.052f,.085f,.108f),24);
            Shape(display,system?PhoneInk:PhoneWhite,17);
            if(system)
            {
                if(!phoneBackdrop)phoneBackdrop=Resources.Load<Texture2D>("AYS07/PhoneWallpaper");
                if(phoneBackdrop)GUI.DrawTexture(new Rect(display.x+2,display.y+14,display.width-4,display.height-28),phoneBackdrop,ScaleMode.StretchToFill);
            }
            var ui=system?Cream:PhoneInk;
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
        void PhoneAtRest(float w,float h)
        {
            var shell=PhoneShell(w,h);
            if(shell.y>=h)return;
            var display=new Rect(shell.x+7,shell.y+7,shell.width-14,shell.height-14);
            PhoneFrame(shell,display,true);
            Text(new Rect(display.x,display.y+34,display.width,40),"18:53",Face.System,30,Cream,true,TextAnchor.MiddleCenter);
            if(showHints&&phoneRaise<.01f)Key(new Rect(shell.x-34,h-PhonePeek+12,25,22),"Q",Cream);
        }

        void PhoneLock(Rect r)
        {
            Text(new Rect(r.x+15,r.y+62,r.width-30,39),"5 grudnia",Face.System,22,Cream,false,TextAnchor.MiddleCenter);
            Text(new Rect(r.x+10,r.y+93,r.width-20,99),"18:53",Face.System,69,Cream,true,TextAnchor.MiddleCenter);
            var panel=new Rect(r.x+18,r.y+213,r.width-36,65);
            Shape(panel,new Color(.08f,.116f,.159f,.83f),8);
            Glyph(Icon.Bell,new Rect(panel.x+13,panel.y+19,24,24),Cream);
            Text(new Rect(panel.x+49,panel.y+12,panel.width-57,21),"Powiadomienia",Face.System,17,Cream,true);
            Text(new Rect(panel.x+49,panel.y+35,panel.width-57,21),"Wiadomości, Krąg i połączenia",Face.System,13,Pale);
            if(Hit(panel))GoPhone(PhonePage.Notifications);
            var unlock=new Rect(r.center.x-82,r.yMax-89,164,43);
            Shape(unlock,WithAlpha(PhoneInk,.78f),8);
            if(QuietButton(unlock,"Odblokuj",Icon.Home,Cream,PhoneBlue))GoPhone(PhonePage.Home);
            Shape(new Rect(r.center.x-32,r.yMax-8,64,3),WithAlpha(Cream,.66f),1.5f);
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
                if(i<3&&!phoneSeen[i])Shape(new Rect(tile.xMax-10,tile.y+3,7,7),new Color(.96f,.71f,.4f),3.5f);
                if(Hit(cell))OpenPhoneApp(i);
            }
        }

        void PhoneNotifications(Rect r)
        {
            Text(new Rect(r.x+22,r.y+64,r.width-44,46),"Powiadomienia",Face.System,26,Cream,true);
            for(int i=0;i<3;i++)
            {
                var line=new Rect(r.x+18,r.y+132+i*86,r.width-36,72);
                var entry=game.Round.Get(Source.Phone,i);
                Shape(line,line.Contains(Event.current.mousePosition)?new Color(.22f,.30f,.39f,.94f):new Color(.10f,.16f,.23f,.90f),7);
                Glyph(PhoneIcons[i],new Rect(line.x+13,line.y+16,24,24),Cream);
                Text(new Rect(line.x+50,line.y+9,line.width-70,19),PhoneNames[i],Face.System,14,Cream,true);
                Text(new Rect(line.x+50,line.y+32,line.width-69,33),entry.title,Face.System,ReaderSize(13),Pale);
                Glyph(Icon.Forward,new Rect(line.xMax-23,line.center.y-7,13,13),Pale);
                if(Hit(line))OpenPhoneApp(i);
            }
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

        void PhoneSms(Rect r,Story story)
        {
            var contact=Byline(story);
            PhoneHeader(r,"Wiadomości",contact.author.Length>0?contact.author:contact.publisher,Icon.Person);
            if(story==null)return;
            float yStart=r.y+137, localWidth=r.width-46;
            var view=new Rect(r.x+12,yStart,r.width-24,r.height-236);
            float count=65;
            foreach(var part in story.fragments)
                count+=part.Visual&&game.quarry?126:Height(part.text,localWidth-52,Face.System,ReaderSize(15))+32;
            bool sent=replied.Contains(story.id);
            readerScroll=GUI.BeginScrollView(view,readerScroll,new Rect(0,0,r.width-39,Mathf.Max(count+36,view.height-2)));
            Text(new Rect(6,5,localWidth-4,24),story.date,Face.System,13,PhoneMuted,false,TextAnchor.MiddleCenter);
            float y=35;
            for(int i=0;i<story.fragments.Length;i++)
            {
                var part=story.fragments[i];
                if(part.Visual&&game.quarry)
                {
                    Photo(new Rect(9,y,localWidth-51,111),story,i,PhoneInk); y+=122;
                    continue;
                }
                float height=Height(part.text,localWidth-59,Face.System,ReaderSize(15))+25;
                var bubble=new Rect(7,y,localWidth-29,height);
                bool selected=game.Round.Contains(Source.Phone,story,i);
                Shape(bubble,selected?new Color(.98f,.90f,.63f):bubble.Contains(Event.current.mousePosition)?new Color(.87f,.92f,.944f):new Color(.90f,.93f,.945f),10);
                Text(new Rect(bubble.x+12,bubble.y+9,bubble.width-33,bubble.height-12),part.text,Face.System,ReaderSize(15),PhoneInk);
                if(selected)Glyph(Icon.Check,new Rect(bubble.xMax-17,bubble.yMax-18,12,12),PhoneBlue);
                if(Hit(bubble))game.SaveFragment(i);
                y+=height+9;
            }
            if(sent)
            {
                var own=new Rect(Mathf.Max(15,localWidth-185),y+5,179,34);
                Shape(own,PhoneBlue,10);
                string text=Time.unscaledTime-sendTime<.18f?"···":"Dzięki. Sprawdzę to.";
                Text(own,text,Face.System,15,Color.white,false,TextAnchor.MiddleCenter);
            }
            GUI.EndScrollView();
            if(QuietButton(new Rect(r.x+17,r.yMax-77,r.width-34,31),sent?"Odpowiedź wysłana":"Odpowiedz „Sprawdzę to”",sent?Icon.Check:Icon.Forward,PhoneBlue,WithAlpha(PhoneBlue,.12f),!sent))
            {
                replied.Add(story.id);
                sendTime=Time.unscaledTime;
                readerScroll.y=10000;
                game.audioRig?.UiTick();
            }
        }

        void PhoneProfile(Rect r,Story story)
        {
            if(story==null)return;
            var who=Byline(story);
            PhoneHeader(r,"Profil","Krąg",Icon.Person);
            Fill(new Rect(r.x+13,r.y+136,r.width-26,74),new Color(.14f,.29f,.36f));
            Shape(new Rect(r.x+24,r.y+176,66,66),PhoneWhite,33);
            Shape(new Rect(r.x+28,r.y+180,58,58),new Color(.81f,.89f,.91f),29);
            Glyph(Icon.Person,new Rect(r.x+42,r.y+194,30,30),PhoneBlue);
            var name=who.author.Length>0?who.author:who.publisher;
            Text(new Rect(r.x+23,r.y+252,r.width-46,49),name,Face.System,ReaderSize(22),PhoneInk,true);
            Text(new Rect(r.x+23,r.y+305,r.width-46,50),who.author.Length>0?who.publisher:"Nazwa wyświetlana przy publikacji",Face.System,ReaderSize(15),PhoneMuted);
            Rule(r.x+23,r.y+367,r.width-46,PhoneLine);
            Text(new Rect(r.x+23,r.y+382,r.width-46,24),"Publikacja w tej rozmowie",Face.System,14,PhoneInk,true);
            if (QuietButton(new Rect(r.x + 17, r.y + 421, r.width - 34, 36), "Wróć do publikacji", Icon.Feed, PhoneBlue, WithAlpha(PhoneBlue, .12f)))
            {
                GoPhone(PhonePage.Feed);

                // hide all comments by default
                AYSGame GameDefinition = FindFirstObjectByType<AYSGame>();
                if (GameDefinition == null) return;
                foreach (PostSO Post in GameDefinition.CurrentFeed.Posts)
                {
                    Post.SetDisplayComments(false);
                }
                SocialScroll = Vector2.zero;
            }
        }

        void PhoneIncoming(Rect r,Story story)
        {
            if(story==null)return;
            if(incomingConnected)
            {
                PhoneHeader(r,"Połączenie",story.source,Icon.Phone);
                Text(new Rect(r.x+23,r.y+143,r.width-46,23),"Zapis wypowiedzi",Face.System,14,PhoneMuted,true);
                Reader(new Rect(r.x+19,r.y+174,r.width-33,r.height-228),story,Face.System,PhoneInk,PhoneMark,PhoneLine);
                return;
            }
            Shape(new Rect(r.center.x-38,r.y+97,76,76),new Color(.13f,.26f,.36f,.91f),38);
            Glyph(Icon.Person,new Rect(r.center.x-18,r.y+116,36,36),Cream);
            Text(new Rect(r.x+21,r.y+199,r.width-42,27),"Połączenie przychodzące",Face.System,16,Pale,false,TextAnchor.MiddleCenter);
            Text(new Rect(r.x+21,r.y+231,r.width-42,91),Byline(story).publisher,Face.System,ReaderSize(24),Cream,true,TextAnchor.UpperCenter);
            float y=r.yMax-146;
            var answer=new Rect(r.x+28,y,r.width-56,43);
            Shape(answer,new Color(.14f,.35f,.31f),10);
            if(QuietButton(answer,"Odbierz",Icon.Phone,Cream,new Color(.18f,.43f,.38f)))
            {
                incomingConnected=true;
                ChangedView();
            }
            if(QuietButton(new Rect(r.center.x-68,y+54,136,35),"Odrzuć",Icon.Close,Cream,WithAlpha(Cream,.16f)))GoPhone(PhonePage.Home);
        }

        void PhoneSocial(Rect r)
        {
            DrawFeed(r);
        }

        class PostRect
        {
            public Rect FullPostRect;
            public Rect UserRect;
            public Rect ContentRect;
            public Rect SeparatorRect;
            public List<Rect> CommentAuthorRects;
            public List<Rect> CommentRects;
        }
        class UserProfileRect
        {
            public Rect NameRect;
            public Rect DescriptionRect;
            public Rect FollowersRect;
        }

        float CalcAllPostsHeight(PostSO[] Posts, Vector2 StartingPosition, float Width, out List<PostRect> PostsRects)
        {
            float OutAllPostsHeight = 0;
            const float IntervalBetweenPosts = 24;
            const float IntervalBetweenContentAndCreator = 12;
            const float PostPadding = 16;
            const float LeftCommentPadding = 16;
            PostsRects = new List<PostRect>();

            GUIStyle CreatorStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };

            GUIStyle ContentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true,
                richText = true
            };

            for (int i = 0; i < Posts.Length; i++)
            {
                PostSO Post = Posts[i];
                PostRect CurrentPostRect = new PostRect();

                float CardHeight = PostPadding * 2;

                float CreatorHeight = CreatorStyle.CalcHeight(new GUIContent(Post.Account.fullName), Width - (PostPadding * 2));
                float ContentHeight = ContentStyle.CalcHeight(new GUIContent(Post.text), Width - (PostPadding * 2));

                CurrentPostRect.UserRect = new Rect(StartingPosition.x + PostPadding + 10.0f, StartingPosition.y + OutAllPostsHeight + PostPadding, Width - (PostPadding * 2), CreatorHeight);
                CardHeight += CreatorHeight + IntervalBetweenContentAndCreator + ContentHeight;

                if (Post.GetDisplayComments())
                {
                    CurrentPostRect.CommentAuthorRects = new List<Rect>();
                    CurrentPostRect.CommentRects = new List<Rect>();
                    float YCursor = CurrentPostRect.UserRect.y + CreatorHeight + IntervalBetweenContentAndCreator + 50.0f;
                    for (int j = 0; j < Post.Comments.Length; j++)
                    {
                        float commentAuthorHeight = ContentStyle.CalcHeight(new GUIContent(Post.Comments[j].Account.fullName), Width - (PostPadding * 2) - LeftCommentPadding);
                        CurrentPostRect.CommentAuthorRects.Add(new Rect(StartingPosition.x + PostPadding + LeftCommentPadding, YCursor, Width - (PostPadding * 2), commentAuthorHeight));
                        CardHeight += commentAuthorHeight;
                        YCursor += commentAuthorHeight;

                        float commentHeight = ContentStyle.CalcHeight(new GUIContent(Post.Comments[j].text), Width - (PostPadding * 2) - LeftCommentPadding);
                        CurrentPostRect.CommentRects.Add(new Rect(StartingPosition.x + PostPadding + LeftCommentPadding, YCursor, Width - (PostPadding * 2), commentHeight));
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
            float OutProfileHeight = 0;
            const float Padding = 20.0f;
            ProfileRects = new UserProfileRect();

            GUIStyle NameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24
            };

            GUIStyle DescriptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true
            };

            GUIStyle FollowersStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold
            };

            float NameHeight = NameStyle.CalcHeight(new GUIContent(User.fullName), Width - (Padding * 2));
            float DescriptionHeight = DescriptionStyle.CalcHeight(new GUIContent(User.description), Width - (Padding * 2));
            float FollowersHeight = FollowersStyle.CalcHeight(new GUIContent(User.followers.ToString("N0") + " Followers"), Width - (Padding * 2));

            float CurrentY = StartingPosition.y + Padding;

            ProfileRects.NameRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - (Padding * 2), NameHeight);
            CurrentY += NameHeight + 20.0f;

            ProfileRects.DescriptionRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - (Padding * 2), DescriptionHeight);
            CurrentY += DescriptionHeight + 30.0f;

            ProfileRects.FollowersRect = new Rect(StartingPosition.x + Padding, CurrentY, Width - (Padding * 2), FollowersHeight);
            CurrentY += FollowersHeight + Padding;

            OutProfileHeight = CurrentY - StartingPosition.y;

            return OutProfileHeight;
        }

        void DrawPosts(PostSO[] Posts, List<PostRect> PostRects, float ContentWidth)
        {
            GUIStyle CreatorStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                normal = { textColor = WebInk }
            };

            GUIStyle ContentStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true,
                richText = true,
                normal = { textColor = WebInk }
            };

            for (int i = 0; i < Posts.Length; i++)
            {
                PostSO Post = Posts[i];

                Fill(PostRects[i].FullPostRect, new UnityEngine.Color(0.12f, 0.14f, 0.19f, 0.35f));

                Rect AvatarRect = new Rect(
                    PostRects[i].UserRect.x - 10.0f,
                    PostRects[i].UserRect.y + 1,
                    5,
                    18
                );

                Fill(AvatarRect, SotialSeparator);

                GUI.Label(PostRects[i].UserRect, Post.Account.fullName, CreatorStyle);

                if (Hit(PostRects[i].UserRect))
                {
                    CurrentlySelectedUser = Post.Account;
                }

                GUI.Label(PostRects[i].ContentRect, Post.text, ContentStyle);


                if (Post.GetDisplayComments())
                {
                    // a frame delay
                    if (Post.GetDisplayComments())
                    {
                        for (int j = 0; j < Post.Comments.Length; j++)
                        {
                            GUI.Label(PostRects[i].CommentAuthorRects[j], Post.Comments[j].Account.fullName, CreatorStyle);
                            GUI.Label(PostRects[i].CommentRects[j], Post.Comments[j].text, ContentStyle);
                        }
                    }
                }

                if (Hit(PostRects[i].ContentRect))
                {
                    Post.SetDisplayComments(!Post.GetDisplayComments());
                }

                if (i < Posts.Length - 1)
                {
                    Fill(PostRects[i].SeparatorRect, SotialSeparator);
                }
            }
        }

        void DrawFeed(Rect r)
        {
            Fill(r, DesktopGlass);

            AYSGame GameDefinition = FindFirstObjectByType<AYSGame>();
            if (GameDefinition == null) return;

            float ContentWidth = r.size.x;
            float HeightInitialOffset = 0.0f;

            bool DrawUserPanel = CurrentlySelectedUser != null;

            Rect ContentScrollBox = r;
            new Rect(
                0,
                HeightInitialOffset,
                ContentWidth + 50.0f,
                r.size.y - HeightInitialOffset
            );

            if (!DrawUserPanel)
            {
                List<PostRect> PostRects = new List<PostRect>();

                float AllPostsHeight = CalcAllPostsHeight(GameDefinition.CurrentFeed.Posts, new Vector2(0, 0), ContentWidth, out PostRects);

                SocialScroll = GUI.BeginScrollView(
                    ContentScrollBox,
                    SocialScroll,
                    new Rect(0, 0, ContentWidth, AllPostsHeight),
                    GUIStyle.none,
                    GUIStyle.none
                );
                DrawPosts(GameDefinition.CurrentFeed.Posts, PostRects, ContentWidth);

                GUI.EndScrollView();
            }
            else
            {
                Rect BackButtonRect = new Rect(ContentScrollBox.x, ContentScrollBox.y, ContentWidth, 30);

                GUIStyle BackSytle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    normal = { textColor = WebInk }
                };

                GUI.Label(BackButtonRect, "<- Back to feed", BackSytle);
                if (Hit(BackButtonRect))
                {
                    CurrentlySelectedUser = null;
                    UserScroll = Vector2.zero;
                    return;
                }

                List<PostSO> UserPosts = new List<PostSO>();

                foreach (PostSO Post in GameDefinition.CurrentFeed.Posts)
                {
                    if (Post.Account == CurrentlySelectedUser)
                    {
                        UserPosts.Add(Post);
                    }
                }

                UserProfileRect ProfileRects;
                float ProfileHeight = CalcUserProfileHeight(CurrentlySelectedUser, Vector2.zero, ContentWidth, out ProfileRects);

                List<PostRect> PostRects = new List<PostRect>();
                float PostsHeight = CalcAllPostsHeight(UserPosts.ToArray(), new Vector2(0, ProfileHeight), ContentWidth, out PostRects);

                float TotalHeight = ProfileHeight + PostsHeight;

                UserScroll = GUI.BeginScrollView(
                    ContentScrollBox,
                    UserScroll,
                    new Rect(0, 0, ContentWidth, TotalHeight),
                    GUIStyle.none,
                    GUIStyle.none
                );

                DrawUserProfile(CurrentlySelectedUser, ProfileRects);
                DrawPosts(UserPosts.ToArray(), PostRects, ContentWidth);

                GUI.EndScrollView();
            }
        }
        void DrawUserProfile(AccountSO User, UserProfileRect ProfileRects)
        {
            GUIStyle NameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                normal = { textColor = WebInk }
            };

            GUIStyle DescriptionStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                wordWrap = true,
                normal = { textColor = WebInk }
            };

            GUIStyle FollowersStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = WebInk }
            };

            GUI.Label(ProfileRects.NameRect, User.fullName, NameStyle);
            GUI.Label(ProfileRects.DescriptionRect, User.description, DescriptionStyle);
            GUI.Label(ProfileRects.FollowersRect, User.followers.ToString("N0") + " Followers", FollowersStyle);
        }
    }
}
