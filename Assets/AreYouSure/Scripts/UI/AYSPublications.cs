using System;
using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly UnityEngine.Color DesktopBlue=new(.13f,.26f,.30f), DesktopInk=new(.048f,.126f,.156f), DesktopGlass=new(.78f,.82f,.79f);
        static readonly UnityEngine.Color SotialSeparator = new (.2f, .2f, .2f);
        static readonly UnityEngine.Color WebInk=new(.13f,.165f,.16f);
        static readonly UnityEngine.Color GazetteInk=new(.15f,.145f,.117f), GazetteRule=new(.27f,.25f,.19f,.43f);
        static readonly UnityEngine.Color NewsRed=new(.43f,.19f,.165f);
        bool pcBrowserMinimized,pcSocialOpen;
        PcPage PcVisiblePage=>pcSocialOpen?PcPage.Social:pcBrowserMinimized?PcPage.Desktop:pcPage;
        bool PcDesktopVisible=>PcVisiblePage==PcPage.Desktop;
        internal bool PcBrowserVisible=>PcVisiblePage is not (PcPage.Desktop or PcPage.Social);
        AYSBrowserContent browserContent;
        AYSBrowserContent BrowserContent => browserContent ? browserContent :
            browserContent=Resources.Load<AYSBrowserContent>("Przegladarka/Przeglądarka");
        Vector2 SocialScroll;
        Vector2 UserScroll;
        AccountSO CurrentlySelectedUser;

        void SetPcBrowserMinimized(bool minimized)
        {
            pcBrowserMinimized=minimized;
            ChangedView(resetReaderScroll:false);
        }

        void OpenPcBrowser()
        {
            pcSocialOpen=false;
            if(pcBrowserMinimized)SetPcBrowserMinimized(false);
            else GoPc(PcPage.Search,game.Channel);
        }

        void SetPcSocialOpen(bool open)
        {
            pcSocialOpen=open;
            if(open&&ActivePcTab!=null)pcBrowserMinimized=true;
            ChangedView(resetReaderScroll:false);
            CurrentlySelectedUser = null;

            // hide all comments by default
            AYSGame GameDefinition = FindFirstObjectByType<AYSGame>();
            if (GameDefinition == null) return;
            foreach (PostSO Post in GameDefinition.CurrentFeed.Posts)
            {
                Post.SetDisplayComments(false);
            }
            SocialScroll = Vector2.zero;
        }

        void Computer(float w,float h)
        {
            var content=BrowserContent;
            if(!content||!content.search||!content.research||!content.wiki)return;
            const float sideMargin=44, topMargin=57, bottomMargin=46;
            var r=new Rect(sideMargin,topMargin,w-2*sideMargin,h-topMargin-bottomMargin);
            Fill(new Rect(r.x+5,r.y+7,r.width,r.height),WithAlpha(Night,.60f));
            Fill(r,DesktopBlue);
            Stroke(r,new  UnityEngine.Color(.52f,.66f,.66f),1);
            var bar=new Rect(r.x+1,r.yMax-37,r.width-2,36);
            Fill(bar,DesktopGlass);
            Rule(bar.x,bar.y,bar.width,Cream);
            if(QuietButton(new Rect(r.x+9,r.yMax-32,106,26),content.desktopButton,Icon.Home,DesktopInk,new UnityEngine.Color(.59f,.69f,.67f),true,PcDesktopVisible)&&!PcDesktopVisible)
            {
                if(pcSocialOpen)SetPcSocialOpen(false);
                else SetPcBrowserMinimized(true);
            }
            if(pcPage!=PcPage.Desktop&&QuietButton(new Rect(r.x+126,r.yMax-32,153,26),content.browserButton,Icon.Globe,DesktopInk,new UnityEngine.Color(.62f,.72f,.68f),true,!pcBrowserMinimized))
                OpenPcBrowser();
            Text(new Rect(r.xMax-84,r.yMax-31,67,23),content.desktopClock,Face.Mono,13,DesktopInk,false,TextAnchor.MiddleRight);
            if(QuietButton(new Rect(r.xMax+4,r.y+3,31,31),"",Icon.Close,Cream,Petrol))game.ExitStation();
            switch(PcVisiblePage)
            {
                case PcPage.Desktop:
                    PcDesktop(r);
                    break;
                case PcPage.Social:
                    PcSocial(r);
                    break;
                default:
                    Browser(r);
                    break;
            }
            StageEntrance(new Rect(r.x+2,r.y+2,r.width-4,r.height-40));
        }

        void PcDesktop(Rect r)
        {
            var content=BrowserContent;
            float x=r.x+26,y=r.y+23;
            if(PcDesktopShortcut(new Rect(x,y,119,76),content.browserButton,Icon.Globe,14))OpenPcBrowser();
            if(PcDesktopShortcut(new Rect(x,y+89,119,76),content.socialButton,Icon.Comments,13))SetPcSocialOpen(true);
            var mark=new Rect(r.x+r.width*.42f,r.y+117,r.width*.50f,241);
            Shape(new Rect(mark.x+12,mark.y+4,90,90),WithAlpha(Cream,.16f),45);
            Shape(new Rect(mark.x+56,mark.y+19,67,67),new  UnityEngine.Color(.27f,.49f,.49f),34);
            Rule(mark.x,mark.y+118,Mathf.Min(172,mark.width),new  UnityEngine.Color(.71f,.79f,.69f));
            Text(new Rect(mark.x,mark.y+127,mark.width,58),content.desktopTitle,Face.Serif,48,Cream);
            Text(new Rect(mark.x+3,mark.y+197,mark.width-6,29),content.desktopSubtitle,Face.System,15,new  UnityEngine.Color(.76f,.83f,.80f));
        }

        bool PcDesktopShortcut(Rect cell,string label,Icon icon,int fontSize)
        {
            var glyph=new Rect(cell.x+37,cell.y+4,33,33);
            Fill(glyph,new Color(.25f,.42f,.44f));
            Stroke(glyph,new Color(.51f,.64f,.60f));
            Glyph(icon,new Rect(glyph.x+4,glyph.y+4,25,25),Cream);
            if(cell.Contains(Event.current.mousePosition))Fill(new Rect(cell.x,cell.y+41,cell.width,26),new Color(.09f,.18f,.22f,.79f));
            Text(new Rect(cell.x,cell.y+41,cell.width,25),label,Face.System,fontSize,Cream,true,TextAnchor.MiddleCenter);
            return Hit(cell);
        }

        void Browser(Rect desk)
        {
            var content=BrowserContent;
            var r=new Rect(desk.x+12,desk.y+13,desk.width-24,desk.height-61);
            Shape(r,BrowserFrameBorder,12);
            var frame=new Rect(r.x+1,r.y+1,r.width-2,r.height-2);
            Shape(frame,BrowserTabBar,11);

            const float topHeight=40, toolbarHeight=45;
            var toolbar=new Rect(frame.x,frame.y+topHeight,frame.width,toolbarHeight);
            Fill(toolbar,BrowserToolbar);
            Rule(toolbar.x,toolbar.yMax,toolbar.width,BrowserTabBorder);

            var badge=new Rect(frame.x+12,frame.y+9,23,23);
            Shape(badge,BrowserAccent,8);
            Glyph(Icon.Globe,new Rect(badge.x+4,badge.y+4,15,15),Color.white);

            var minimize=new Rect(frame.xMax-79,frame.y+5,35,30);
            var close=new Rect(frame.xMax-42,frame.y+5,35,30);
            if(PcChromeButton(minimize,Icon.Minus,BrowserHover))
            {
                SetPcBrowserMinimized(true);
                return;
            }
            if(PcChromeButton(close,Icon.Close,BrowserCloseHover))
            {
                GoPc(PcPage.Desktop,game.Channel);
                return;
            }

            PcTabStrip(Rect.MinMaxRect(badge.xMax+10,frame.y+7,minimize.x-12,toolbar.y),content);
            if(PcDesktopVisible)return;

            const float navSize=33;
            float x=toolbar.x+10,y=toolbar.center.y-navSize*.5f;
            if(PcChromeButton(new Rect(x,y,navSize,navSize),Icon.NavigateBack,BrowserHover,CanPcGoBack))PcHistory(-1);
            if(PcChromeButton(new Rect(x+36,y,navSize,navSize),Icon.NavigateForward,BrowserHover,ActivePcTab.forward.Count>0))PcHistory(1);
            if(PcChromeButton(new Rect(x+72,y,navSize,navSize),Icon.Home,BrowserHover))OpenPcHome();

            var address=new Rect(x+117,y,toolbar.width-140,navSize);
            Shape(address,BrowserAddressBorder,17);
            Shape(new Rect(address.x+1,address.y+1,address.width-2,address.height-2),BrowserAddress,16);
            Glyph(Icon.Globe,new Rect(address.x+13,address.center.y-8,16,16),BrowserAccent);
            GUI.Label(new Rect(address.x+37,address.y,address.width-53,address.height),PcPageAddress(content),
                Style(Face.Sans,14,BrowserText,false,TextAnchor.MiddleLeft,false));
            var paper=Rect.MinMaxRect(frame.x,toolbar.yMax+1,frame.xMax,frame.yMax);
            BeginPcHover(paper);
            if(pcPage is PcPage.ResearchArchive or PcPage.WeatherReport)
            {
                PcResearchPage(paper);
                return;
            }
            if(pcPage==PcPage.WikiArticle)
            {
                PcWikiPage(paper);
                return;
            }
            if(pcPage==PcPage.NewsArticle)
            {
                PcNewsPage(paper);
                return;
            }
            if(pcPage==PcPage.NewsIndex)
            {
                PcNewsIndex(paper);
                return;
            }
            if(pcPage is PcPage.AtlasIndex or PcPage.AtlasArticle)
            {
                PcAtlas(paper);
                return;
            }
            if(pcPage==PcPage.Search||pcPage==PcPage.SearchPlaceholder)
                PcSearch(paper);
        }

        void OpenPcHome()
        {
            ActivePcTab.searchScroll=Vector2.zero;
            GoPc(PcPage.Search,game.Channel);
        }

        string PcPageAddress(AYSBrowserContent content) => pcPage switch
        {
            PcPage.Search=>content.search.address,
            PcPage.SearchPlaceholder=>ActivePcTab.result?.address,
            PcPage.ResearchArchive=>content.research.address,
            PcPage.WeatherReport=>ActivePcTab.article?.address??content.research.fallbackReport?.address,
            PcPage.WikiArticle=>content.wiki.address,
            PcPage.NewsIndex=>content.news?.address,
            PcPage.NewsArticle=>ActivePcTab.article?.address??content.news?.fallbackArticle?.address,
            PcPage.AtlasIndex=>content.atlas?.address,
            PcPage.AtlasArticle=>ActivePcTab.article?.address,
            _=>null
        };

        void SetNewspaperZoom(bool value)
        {
            newspaperZoom=value;
            ChangedView();
        }

        void Newspaper(float w,float h,Story story)
        {
            if(story==null)return;
            var focus=game.GetComponent<AYSInteractionFocus>();
            var projected=focus?focus.PageRect:Rect.zero;
            var left=new Rect(projected.x*w,projected.y*h,projected.width*w,projected.height*h);
            if(left.width>100)
            {
                float pad=left.width*.06f;
                float y=left.y+left.height*.067f;
                int mast=Mathf.RoundToInt(left.width*.083f);
                Text(new Rect(left.x+pad,y,left.width-2*pad,42),"Dziennik Doliny",Face.Serif,mast,GazetteInk,true,TextAnchor.MiddleCenter);
                y+=42;
                Rule(left.x+pad,y,left.width-2*pad,GazetteInk);
                Text(new Rect(left.x+pad,y+3,left.width-2*pad,22),$"{story.date}  ·  Wydanie lokalne  ·  3,50 zł",
                    Face.Mono,11,GazetteInk,false,TextAnchor.MiddleCenter);
                y+=29;
                float column=(left.width-2.7f*pad)*.5f;
                for(int i=0;i<3;i++)
                {
                    var item=game.Round.Get(Source.Newspaper,i);
                    bool main=i==game.Channel;
                    int slot=(i-game.Channel+3)%3;
                    var r=main?new Rect(left.x+pad,y,column,left.yMax-y-pad):
                        new Rect(left.x+left.width*.527f,y+(slot-1)*(left.yMax-y-pad)*.50f,column,(left.yMax-y-pad)*.48f);
                    if(r.Contains(Event.current.mousePosition))Fill(r,WithAlpha(NewsRed,.10f));
                    if(Hit(r)){NewspaperPage(i);SetNewspaperZoom(true);}
                    OutlineArticle(r,item,main);
                }
                Vertical(left.center.x,y,left.yMax-y-pad,GazetteRule);
            }

            var body=new Rect(w*.535f,h*.129f,w*.409f,h*.702f);
            float bx=body.x+21, bw=body.width-42, by=body.y+14;
            Shape(new Rect(body.x,body.y,body.width,body.height),new  UnityEngine.Color(.060f,.061f,.050f,.85f),4);
            Rule(bx,by,bw,WithAlpha(Cream,.40f));by+=11;
            var (publisher,author)=Byline(story);
            Text(new Rect(bx,by,bw,24),publisher,Face.Serif,17,Cream,true);by+=29;
            int titleSize=ReaderSize(28);
            float headline=Height(story.title,bw,Face.Serif,titleSize,true);
            Text(new Rect(bx,by,bw,headline),story.title,Face.Serif,titleSize,Cream,true);
            by+=headline+7;
            Text(new Rect(bx,by,bw,32),(author.Length>0?author+"  ·  ":"")+story.date,Face.Sans,13,Pale);
            by+=33;
            Rule(bx,by,bw,WithAlpha(Cream,.28f));by+=8;
            Reader(new Rect(bx-5,by,bw+10,Mathf.Max(80,body.yMax-by-46)),story,Face.Serif,Cream,WithAlpha(Brass,.39f),WithAlpha(Cream,.16f),Source.Newspaper);
            var strip=new Rect(bx,body.yMax-35,bw,28);
            var middle=new Rect(strip.x,strip.y,158,28);
            if(QuietButton(new Rect(middle.x,middle.y,27,27),"",Icon.Back,Cream,Petrol,game.Channel>0))NewspaperPage(game.Channel-1);
            Text(middle,$"{game.Channel+1} / 3",Face.Mono,12,Pale,true,TextAnchor.MiddleCenter);
            if(QuietButton(new Rect(middle.xMax-27,middle.y,27,27),"",Icon.Forward,Cream,Petrol,game.Channel<2))NewspaperPage(game.Channel+1);
            if(QuietButton(new Rect(strip.xMax-90,strip.y,90,27),"Odłóż",Icon.Close,Cream,Petrol))game.ExitStation();
        }

        void OutlineArticle(Rect r,Story story,bool main)
        {
            int type=main?18:14;
            float h=Height(story.title,r.width-5,Face.Serif,type,true);
            Text(new Rect(r.x+2,r.y+4,r.width-4,Mathf.Min(r.height-4,h)),story.title,Face.Serif,type,GazetteInk,true);
            float y=r.y+9+h;
            if(y>=r.yMax)return;
            Rule(r.x+2,y,r.width-4,GazetteRule);y+=5;
            foreach(var part in story.fragments)
            {
                if(r.yMax-y<24)break;
                if(part.Visual)
                {
                    if(!game.quarry)continue;
                    float photo=Mathf.Min(r.yMax-y-14,r.width*.55f);
                    GUI.DrawTexture(new Rect(r.x+2,y,r.width-4,photo),game.quarry,ScaleMode.ScaleAndCrop);
                    y+=photo+5;
                    continue;
                }
                float height=Mathf.Min(r.yMax-y,Height(part.text,r.width-4,Face.Serif,11));
                Text(new Rect(r.x+2,y,r.width-4,height),part.text,Face.Serif,11,GazetteInk);
                y+=height+6;
            }
        }

        void NewspaperPage(int channel)
        {
            game.SelectChannel(Mathf.Clamp(channel,0,2));
            ChangedView();
        }

        void PcSocial(Rect r)
        {
            DrawFeed(r);
        }

        class PostRect
        {
            public Rect UserRect;
            public Rect ContentRect;
            public Rect SeparatorRect;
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

                CurrentPostRect.ContentRect = new Rect(StartingPosition.x + PostPadding, CurrentPostRect.UserRect.y + CreatorHeight + IntervalBetweenContentAndCreator, Width - (PostPadding * 2), ContentHeight);

                CurrentPostRect.SeparatorRect = new Rect(StartingPosition.x, StartingPosition.y + OutAllPostsHeight + CardHeight + (IntervalBetweenPosts * 0.5f), Width, 1);

                OutAllPostsHeight += CardHeight + IntervalBetweenPosts;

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

                Rect CardRect = new Rect(
                    0,
                    PostRects[i].UserRect.y - 16,
                    ContentWidth,
                    PostRects[i].ContentRect.yMax - PostRects[i].UserRect.y + 32
                );

                Fill(CardRect, new UnityEngine.Color(0.12f, 0.14f, 0.19f, 0.35f));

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

            float ContentWidth = r.size.x * 0.3f;
            float HeightInitialOffset = 150.0f;

            bool DrawUserPanel = CurrentlySelectedUser != null;

            Rect ContentScrollBox = new Rect(
                (r.size.x * 0.5f) - (ContentWidth * 0.5f),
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
                Rect BackButtonRect = new Rect(ContentScrollBox.x, ContentScrollBox.y - 40, ContentWidth, 30);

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
