using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly UnityEngine.Color
            DesktopFallback=Color32From(66,20,73), DesktopFrame=Color32From(63,41,62),
            DesktopButtonHover=Color32From(51,51,51), DesktopButtonActive=Color32From(32,32,32);
        static readonly UnityEngine.Color GazetteInk=new(.15f,.145f,.117f), GazetteRule=new(.27f,.25f,.19f,.43f);
        static readonly UnityEngine.Color NewsRed=new(.43f,.19f,.165f);
        bool pcBrowserMinimized;
        PcPage PcVisiblePage=>pcBrowserMinimized?PcPage.Desktop:pcPage;
        bool PcDesktopVisible=>PcVisiblePage==PcPage.Desktop;
        internal bool PcBrowserVisible=>PcVisiblePage is not (PcPage.Desktop);
        AYSBrowserContent browserContent;
        AYSBrowserContent BrowserContent => browserContent ? browserContent :
            browserContent=Resources.Load<AYSBrowserContent>("Przegladarka/Przeglądarka");

        void SetPcBrowserMinimized(bool minimized)
        {
            pcBrowserMinimized=minimized;
            ChangedView(resetReaderScroll:false);
        }

        void OpenPcBrowser()
        {
            if(pcBrowserMinimized)SetPcBrowserMinimized(false);
            else GoPc(PcPage.Search,game.Channel);
        }


        void Computer(float w,float h,Rect phone)
        {
            var content=BrowserContent;
            if(!content||!content.search||!content.research||!content.wiki)return;
            const float sideMargin=44, topMargin=57, bottomMargin=46;
            var r=new Rect(sideMargin,topMargin,w-2*sideMargin,h-topMargin-bottomMargin);
            float scale=Mathf.Min(r.width/1920f,r.height/1080f);
            Fill(new Rect(r.x+5,r.y+7,r.width,r.height),WithAlpha(Night,.60f));
            if(content.desktopWallpaper)GUI.DrawTexture(r,content.desktopWallpaper,ScaleMode.ScaleAndCrop);
            else Fill(r,DesktopFallback);
            Stroke(r,DesktopFrame);

            float barHeight=90*scale;
            var bar=new Rect(r.x+1,r.yMax-barHeight,r.width-2,barHeight-1);
            var workspace=Rect.MinMaxRect(r.x+1,r.y+1,r.xMax-1,bar.y);
            PcTaskbar(bar,phone,content,scale);
            if(QuietButton(new Rect(r.xMax+4,r.y+3,31,31),"",Icon.Close,Cream,Petrol))game.ExitStation();
            if(PcDesktopVisible)
                PcDesktop(workspace,content,scale);
            else
                Browser(workspace);
            StageEntrance(workspace);
        }

        void PcTaskbar(Rect bar,Rect phone,AYSBrowserContent content,float scale)
        {
            Fill(bar,Color.black);
            float buttonY=bar.y+9*scale, buttonHeight=bar.height-18*scale;
            var desktop=new Rect(bar.x+49*scale,buttonY,228*scale,buttonHeight);
            if(PcTaskbarButton(desktop,content.desktopButton,content.desktopIconArtwork,Icon.Home,scale,false)
                && !PcDesktopVisible)
                SetPcBrowserMinimized(true);

            if(pcPage!=PcPage.Desktop)
            {
                var app=new Rect(desktop.xMax+14*scale,buttonY,230*scale,buttonHeight);
                if(PcTaskbarButton(app,content.browserButton,content.browserIconArtwork,Icon.Globe,scale,!pcBrowserMinimized))
                    OpenPcBrowser();
            }

            var clock=new Rect(bar.xMax-344*scale,bar.y,318*scale,bar.height);
            if(clock.Overlaps(phone))clock.x=phone.xMin-clock.width-24*scale;
            Text(clock,content.desktopClock,Face.Sans,Mathf.RoundToInt(36*scale),Color.white,false,TextAnchor.MiddleRight);
        }

        bool PcTaskbarButton(Rect button,string label,Texture2D artwork,Icon fallback,float scale,bool active)
        {
            bool hover=GUI.enabled&&button.Contains(Event.current.mousePosition);
            if(active||hover)Shape(button,hover?DesktopButtonHover:DesktopButtonActive,10*scale);
            float iconSize=42*scale;
            var icon=new Rect(button.x+17*scale,button.center.y-iconSize*.5f,iconSize,iconSize);
            DrawPcDesktopIcon(icon,artwork,fallback);
            float labelX=icon.xMax+30*scale;
            Text(new Rect(labelX,button.y,button.xMax-labelX,button.height),label,Face.Sans,
                Mathf.RoundToInt(36*scale),Color.white,false,TextAnchor.MiddleLeft);
            return Hit(button);
        }

        void PcDesktop(Rect workspace,AYSBrowserContent content,float scale)
        {
            float iconSize=135*scale;
            var icon=new Rect(workspace.x+workspace.width*(117f/1920f),workspace.y+108*scale,iconSize,iconSize);
            var label=new Rect(icon.center.x-110*scale,icon.yMax+9*scale,220*scale,52*scale);
            var shortcut=Rect.MinMaxRect(label.x,icon.y-8*scale,label.xMax,label.yMax);
            if(GUI.enabled&&shortcut.Contains(Event.current.mousePosition))
                Shape(shortcut,WithAlpha(Color.black,.20f),13*scale);
            DrawPcDesktopIcon(icon,content.browserIconArtwork,Icon.Globe);
            Text(label,content.browserButton,Face.Sans,Mathf.RoundToInt(36*scale),Color.white,false,TextAnchor.MiddleCenter);
            if(Hit(shortcut))OpenPcBrowser();
        }

        static void DrawPcDesktopIcon(Rect rect,Texture2D artwork,Icon fallback)
        {
            if(artwork)GUI.DrawTexture(rect,artwork,ScaleMode.ScaleToFit);
            else Glyph(fallback,rect,Color.white);
        }

        void Browser(Rect desk)
        {
            var content=BrowserContent;
            var r=new Rect(desk.x+12,desk.y+13,desk.width-24,desk.height-25);
            Shape(r,BrowserFrameBorder,12);
            var frame=new Rect(r.x+1,r.y+1,r.width-2,r.height-2);
            Shape(frame,BrowserTabBar,11);

            var toolbarArtwork=content.toolbarArtwork;
            float toolbarHeight=toolbarArtwork ? Mathf.Clamp(frame.width*toolbarArtwork.height/toolbarArtwork.width,29,45) : 45;
            var toolbar=new Rect(frame.x,frame.y,frame.width,toolbarHeight);
            if(toolbarArtwork)GUI.DrawTexture(toolbar,toolbarArtwork,ScaleMode.StretchToFill);
            else Fill(toolbar,BrowserToolbar);
            Rule(toolbar.x,toolbar.yMax,toolbar.width,BrowserTabBorder);

            float windowControlY=toolbar.center.y-15;
            var minimize=toolbarArtwork ? ToolbarArtworkRect(toolbar,76,10,40,40) : new Rect(toolbar.xMax-79,windowControlY,35,30);
            var close=toolbarArtwork ? ToolbarArtworkRect(toolbar,18,10,40,40) : new Rect(toolbar.xMax-42,windowControlY,35,30);
            Color buttonHover=toolbarArtwork ? WithAlpha(Color.white,.34f) : BrowserHover;
            if(PcChromeButton(minimize,Icon.Minus,buttonHover))
            {
                SetPcBrowserMinimized(true);
                return;
            }
            if(PcChromeButton(close,Icon.Close,toolbarArtwork ? buttonHover : BrowserCloseHover))
            {
                GoPc(PcPage.Desktop,game.Channel);
                return;
            }

            var tabs=new Rect(frame.x+12,toolbar.yMax+6,frame.width-24,33);
            PcTabStrip(tabs,content);
            if(PcDesktopVisible)return;

            const float navSize=33;
            float x=toolbar.x+10,y=toolbar.center.y-navSize*.5f;
            var back=toolbarArtwork ? ToolbarArtworkRect(toolbar,1720,12,80,36) : new Rect(x,y,navSize,navSize);
            var forward=toolbarArtwork ? ToolbarArtworkRect(toolbar,1830,12,80,36) : new Rect(x+36,y,navSize,navSize);
            var home=toolbarArtwork ? ToolbarArtworkRect(toolbar,134,10,40,40) : new Rect(x+72,y,navSize,navSize);
            if(PcChromeButton(back,Icon.NavigateBack,buttonHover,CanPcGoBack))PcHistory(-1);
            if(PcChromeButton(forward,Icon.NavigateForward,buttonHover,ActivePcTab.forward.Count>0))PcHistory(1);
            if(PcChromeButton(home,Icon.Home,buttonHover))OpenPcHome();

            var address=toolbarArtwork ? ToolbarArtworkRect(toolbar,384,17,1156,27) :
                Rect.MinMaxRect(x+117,y,minimize.x-12,y+navSize);
            if(!toolbarArtwork)
            {
                Shape(address,BrowserAddressBorder,17);
                Shape(new Rect(address.x+1,address.y+1,address.width-2,address.height-2),BrowserAddress,16);
            }
            float addressIcon=Mathf.Min(16,address.height-4);
            Glyph(Icon.Globe,new Rect(address.x+13,address.center.y-addressIcon*.5f,addressIcon,addressIcon),BrowserAccent);
            GUI.Label(new Rect(address.x+37,address.y,address.width-53,address.height),PcPageAddress(content),
                Style(Face.Sans,14,BrowserText,false,TextAnchor.MiddleLeft,false));
            var paper=Rect.MinMaxRect(frame.x,tabs.yMax+1,frame.xMax,frame.yMax);
            BeginPcHover(paper);
            if(pcPage is PcPage.ResearchArchive or PcPage.WeatherReport or PcPage.ResearchAuthor)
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
            if(pcPage is PcPage.NewsArchive or PcPage.NewsArchiveEntry or PcPage.NewsWeather)
            {
                PcOnatArchive(paper);
                return;
            }
            if(pcPage==PcPage.Search||pcPage==PcPage.SearchPlaceholder)
                PcSearch(paper);
        }

        // The toolbar artwork is 1920 × 54. Position live controls in its illustrated buttons and address field.
        static Rect ToolbarArtworkRect(Rect toolbar,float x,float y,float width,float height) =>
            new(toolbar.x+x*toolbar.width/1920f,toolbar.y+y*toolbar.height/54f,width*toolbar.width/1920f,height*toolbar.height/54f);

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
            PcPage.ResearchAuthor=>ActivePcTab.researchAuthor?.address,
            PcPage.WikiArticle=>content.WikiArticleFor(ActivePcTab.result)?.address,
            PcPage.NewsIndex=>content.news?.address,
            PcPage.NewsArchive=>OnatArchiveAddress(content.news),
            PcPage.NewsArchiveEntry=>OnatArchiveEntryAddress(content.news),
            PcPage.NewsWeather=>OnatWeatherAddress(content.news),
            PcPage.NewsArticle=>ActivePcTab.article?.address??content.news?.fallbackArticle?.address,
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
            Reader(new Rect(bx-5,by,bw+10,Mathf.Max(80,body.yMax-by-46)),story,Face.Serif,Cream,WithAlpha(Cream,.16f),Source.Newspaper);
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
                if(part.Visual&&game.storyIllustration)
                {
                    float photo=Mathf.Min(r.yMax-y-14,r.width*.55f);
                    GUI.DrawTexture(new Rect(r.x+2,y,r.width-4,photo),game.storyIllustration,ScaleMode.ScaleAndCrop);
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

    }
}
