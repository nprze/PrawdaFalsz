using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly UnityEngine.Color DesktopBlue=new(.13f,.26f,.30f), DesktopInk=new(.048f,.126f,.156f), DesktopGlass=new(.78f,.82f,.79f);
        static readonly UnityEngine.Color SotialSeparator = new (.2f, .2f, .2f);
        static readonly UnityEngine.Color DesktopPaper=new(.967f,.962f,.928f), WebInk=new(.13f,.165f,.16f), WebLink=new(.12f,.33f,.40f);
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
            string[] app={content.browserButton,content.archiveButton,content.documentsButton,content.socialButton};
            Icon[] icons={Icon.Globe,Icon.Archive,Icon.Paper,Icon.Comments};
            for(int i=0;i<app.Length;i++)
            {
                var cell=new Rect(x,y+i*89,119,76);
                var glyph=new Rect(x+37,cell.y+4,33,33);
                Fill(glyph,new  UnityEngine.Color(.25f,.42f,.44f));
                Stroke(glyph,new  UnityEngine.Color(.51f,.64f,.60f));
                Glyph(icons[i],new Rect(glyph.x+4,glyph.y+4,25,25),Cream);
                if(cell.Contains(Event.current.mousePosition))Fill(new Rect(cell.x,cell.y+41,cell.width,26),new UnityEngine.Color(.09f,.18f,.22f,.79f));
                Text(new Rect(cell.x,cell.y+41,cell.width,25),app[i],Face.System,i==3?13:14,Cream,true,TextAnchor.MiddleCenter);
                if(Hit(cell))
                {
                    if(i==0)OpenPcBrowser();
                    else if(i==1)GoPc(PcPage.Results,1);
                    else if(i==3)SetPcSocialOpen(true);
                    else
                    {
                        int chosen=0;
                        for(int j=0;j<3;j++)
                            if(game.Round.Get(Source.Computer,j).id=="observatory")chosen=j;
                        GoPc(PcPage.Document,chosen);
                    }
                }
            }
            var mark=new Rect(r.x+r.width*.42f,r.y+117,r.width*.50f,241);
            Shape(new Rect(mark.x+12,mark.y+4,90,90),WithAlpha(Cream,.16f),45);
            Shape(new Rect(mark.x+56,mark.y+19,67,67),new  UnityEngine.Color(.27f,.49f,.49f),34);
            Rule(mark.x,mark.y+118,Mathf.Min(172,mark.width),new  UnityEngine.Color(.71f,.79f,.69f));
            Text(new Rect(mark.x,mark.y+127,mark.width,58),content.desktopTitle,Face.Serif,48,Cream);
            Text(new Rect(mark.x+3,mark.y+197,mark.width-6,29),content.desktopSubtitle,Face.System,15,new  UnityEngine.Color(.76f,.83f,.80f));
        }

        void Browser(Rect desk)
        {
            var content=BrowserContent;
            var r=new Rect(desk.x+12,desk.y+13,desk.width-24,desk.height-61);
            Fill(r,DesktopGlass);
            Stroke(r,new  UnityEngine.Color(.07f,.15f,.15f),1);
            Fill(new Rect(r.x+1,r.y+1,r.width-2,29),DesktopInk);
            Glyph(Icon.Globe,new Rect(r.x+8,r.y+6,18,18),Cream);
            Text(new Rect(r.x+34,r.y+6,r.width-117,23),pcPage==PcPage.Document?content.documentBrowserTitle:content.browserTitle,Face.System,14,Cream,true);
            if(QuietButton(new Rect(r.xMax-62,r.y+3,26,23),"",Icon.Minus,Cream,WebLink))
            {
                SetPcBrowserMinimized(true);
                return;
            }
            if(QuietButton(new Rect(r.xMax-32,r.y+3,26,23),"",Icon.Close,Cream,WebLink))
            {
                GoPc(PcPage.Desktop,game.Channel);
                return;
            }
            float y=r.y+33;
            if(QuietButton(new Rect(r.x+5,y,31,28),"",Icon.Back,DesktopInk,new Color(.64f,.70f,.66f),CanPcGoBack))PcHistory(-1);
            if(QuietButton(new Rect(r.x+37,y,31,28),"",Icon.Forward,DesktopInk,new Color(.64f,.70f,.66f),ActivePcTab.forward.Count>0))PcHistory(1);
            if(QuietButton(new Rect(r.x+69,y,31,28),"",Icon.Home,DesktopInk,new Color(.64f,.70f,.66f)))OpenPcHome();
            PcTabStrip(new Rect(r.x+8,r.y+66,r.width-16,27),content);
            if(PcDesktopVisible)return;

            var story=game.Current;
            var address=new Rect(r.x+108,y+2,r.width-119,24);
            Fill(address,DesktopPaper);
            Stroke(address,WithAlpha(DesktopInk,.25f));
            string url=PcPageAddress(content,story);
            Text(new Rect(address.x+8,address.y+4,address.width-16,16),url,Face.Mono,12,DesktopInk,false,TextAnchor.UpperLeft);
            var paper=new Rect(r.x+4,r.y+94,r.width-8,r.height-99);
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
            {
                PcSearch(paper);
                return;
            }
            Fill(paper,DesktopPaper);
            if(pcPage==PcPage.Results)PcResults(paper);
            if(pcPage==PcPage.Article&&story!=null)PcArticle(paper,story);
            if(pcPage==PcPage.Document&&story!=null)PcDocument(paper,story);
        }

        void OpenPcHome()
        {
            ActivePcTab.searchScroll=Vector2.zero;
            GoPc(PcPage.Search,game.Channel);
        }

        string PcPageAddress(AYSBrowserContent content,Story story) => pcPage switch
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
            PcPage.Results=>content.localIndexAddress,
            PcPage.Document=>content.documentAddressPrefix+story?.id,
            PcPage.Article=>(story?.id=="archive"?content.archiveAddressPrefix:content.newsAddressPrefix)+story?.id,
            _=>null
        };

        void PcResults(Rect r)
        {
            var content=BrowserContent;
            var heading=new Rect(r.x+23,r.y+17,r.width-46,45);
            float headingHover=PcHover(PcBrandHover,heading,4.8f);
            Text(heading,content.localIndexTitle,Face.Serif,32,Color.Lerp(WebInk,WebLink,headingHover),true);
            Text(new Rect(r.x+24,r.y+66,r.width-48,24),content.localIndexDescription,Face.System,15,WebInk);
            Rule(r.x+24,r.y+99,r.width-48,WithAlpha(WebInk,.29f));
            Fill(new Rect(r.x+24,r.y+98,(r.width-48)*headingHover,2),WithAlpha(WebLink,headingHover*.65f));
            for(int i=0;i<3;i++)
            {
                var item=game.Round.Get(Source.Computer,i);
                var row=new Rect(r.x+19,r.y+109+i*77,r.width-38,71);
                Fill(row,WithAlpha(new Color(.84f,.89f,.85f),PcHover(i,row)));
                Text(new Rect(row.x+7,row.y+5,row.width-42,31),item.title,Face.Serif,ReaderSize(19),WebLink,true);
                Text(new Rect(row.x+8,row.y+38,row.width-40,25),$"{Byline(item).publisher}   {content.bylineSeparator}   {item.date}",Face.System,13,WebInk);
                Glyph(Icon.Forward,new Rect(row.xMax-28,row.y+25,17,17),WebLink);
                if(Hit(row))GoPc(PcPage.Article,i);
                Rule(row.x+7,row.yMax,row.width-14,WithAlpha(WebInk,.16f));
            }
        }

        void PcArticle(Rect r,Story story)
        {
            var content=BrowserContent;
            var (publisher,author)=Byline(story);
            bool archive=story.id=="archive";
            var tint=archive?NewsRed:new  UnityEngine.Color(.15f,.32f,.30f);
            Fill(new Rect(r.x,r.y,r.width,archive?53:42),tint);
            var masthead=new Rect(r.x+21,r.y+5,r.width-43,archive?45:33);
            float mastheadHover=PcHover(PcBrandHover,masthead);
            float markerHeight=26*mastheadHover;
            Fill(new Rect(r.x+12,masthead.center.y+13-markerHeight,3,markerHeight),WithAlpha(Brass,mastheadHover));
            Text(masthead,publisher,archive?Face.Serif:Face.System,archive?24:20,
                Color.Lerp(Cream,Brass,mastheadHover),true,TextAnchor.MiddleLeft);
            float y=r.y+(archive?64:53);
            string category=archive?content.archivedArticleCategory:story.id=="observatory"?content.observatoryArticleCategory:content.newsArticleCategory;
            Text(new Rect(r.x+23,y,r.width-45,24),category,Face.System,13,tint,true);
            y+=24;
            int heading=ReaderSize(29);
            float titleHeight=Height(story.title,r.width-46,Face.Serif,heading,true);
            Text(new Rect(r.x+22,y,r.width-44,titleHeight),story.title,Face.Serif,heading,WebInk,true);
            y+=titleHeight+6;
            Text(new Rect(r.x+23,y,r.width-46,24),(author.Length>0?$"{author}    {content.bylineSeparator}    ":"")+story.date,Face.System,14,WebInk);
            y+=28;
            Rule(r.x+23,y,r.width-46,WithAlpha(tint,.34f)); y+=8;
            float side=archive?r.width*.70f:r.width*.72f;
            Reader(new Rect(r.x+19,y,side-20,r.yMax-y-14),story,archive?Face.Serif:Face.Sans,WebInk,new  UnityEngine.Color(.99f,.83f,.35f),WithAlpha(WebInk,.13f));
            float x=r.x+side+6,column=r.xMax-x-16;
            Vertical(x-7,y,r.yMax-y-13,WithAlpha(tint,.25f));
            Text(new Rect(x+4,y+1,column-7,25),archive?content.archiveRelatedTitle:content.indexRelatedTitle,Face.System,13,tint,true);
            y+=26;
            for(int i=0;i<3;i++)
            {
                if(i==game.Channel)continue;
                var other=game.Round.Get(Source.Computer,i);
                var link=new Rect(x+2,y,column-4,56);
                Fill(link,WithAlpha(new Color(.86f,.89f,.83f),PcHover(i,link)));
                Text(new Rect(link.x+4,link.y+4,link.width-8,49),other.title,Face.System,ReaderSize(14),WebLink,true);
                if(Hit(link))GoPc(PcPage.Article,i);
                y+=58;
            }
        }

        void PcDocument(Rect r,Story story)
        {
            var content=BrowserContent;
            var who=Byline(story);
            bool report=story.id=="observatory";
            var tint=new  UnityEngine.Color(.18f,.29f,.35f);
            var gutter=new Rect(r.x+23,r.y+17,r.width-46,r.height-31);
            var view=new Rect(gutter.x,gutter.y,gutter.width,gutter.height);
            float ww=view.width-19, hTitle=Height(story.title,ww-20,Face.Serif,ReaderSize(27),true);
            float y=11;
            float total=253+hTitle;
            foreach(var part in story.fragments)total+=part.Visual&&game.quarry?ww*.47f+56:Height(part.text,ww-42,Face.Serif,ReaderSize(16))+20;
            var tab=ActivePcTab;
            tab.readerScroll=GUI.BeginScrollView(view,tab.readerScroll,new Rect(0,0,ww,Mathf.Max(total,view.height-2)));
            Rule(2,y,ww-4,tint);y+=10;
            var publisherArea=new Rect(6,y,ww-12,31);
            float publisherHover=PcHover(PcBrandHover,publisherArea);
            float publisherWidth=Style(Face.System,18,tint,true,TextAnchor.UpperLeft,false).CalcSize(new GUIContent(who.publisher)).x;
            Shape(new Rect(publisherArea.x-3,publisherArea.y-3,Mathf.Min(publisherWidth+10,publisherArea.width),27),
                WithAlpha(WebLink,.14f*publisherHover),3);
            Text(publisherArea,who.publisher,Face.System,18,Color.Lerp(tint,WebLink,publisherHover),true);y+=34;
            Text(new Rect(6,y,ww-12,23),(report?content.reportDocumentLabel:content.recordDocumentLabel)+$"   {content.documentIdSeparator}   "+story.id.ToUpperInvariant(),Face.Mono,13,tint);y+=28;
            Text(new Rect(6,y,ww-12,hTitle),story.title,Face.Serif,ReaderSize(27),WebInk,true);y+=hTitle+11;
            Fill(new Rect(4,y,ww-8,29),new  UnityEngine.Color(.87f,.90f,.88f));
            Text(new Rect(13,y+5,118,22),content.publicationLabel,Face.System,14,tint,true);
            Text(new Rect(128,y+5,ww-141,22),story.date,Face.System,14,WebInk);y+=35;
            Text(new Rect(13,y+2,118,22),content.originLabel,Face.System,14,tint,true);
            Text(new Rect(128,y+2,ww-141,24),who.author.Length>0?who.author:who.publisher,Face.System,14,WebInk);y+=36;
            Rule(6,y,ww-12,WithAlpha(tint,.26f));y+=13;
            if(report)
            {
                Text(new Rect(7,y,ww-14,24),content.reportTimelineTitle,Face.System,14,tint,true);y+=27;
                var steps=content.reportTimelineSteps;
                float column=(ww-16)/Mathf.Max(1,steps.Length);
                for(int i=0;i<steps.Length;i++)
                {
                    var step=new Rect(7+column*i,y,column-6,30);
                    Rule(step.x,step.yMax,step.width,WithAlpha(tint,.43f));
                    Text(step,steps[i],Face.System,13,tint,false,TextAnchor.MiddleCenter);
                }
                y+=44;
            }
            Text(new Rect(7,y,ww-12,26),report?content.reportBodyTitle:content.documentBodyTitle,Face.System,16,tint,true);y+=28;
            for(int i=0;i<story.fragments.Length;i++)
            {
                var p=story.fragments[i];
                if(p.Visual&&game.quarry) { Photo(new Rect(9,y,ww-18,ww*.42f),story,i,tint); y+=ww*.42f+8; }
                float height=Height(p.text,ww-42,Face.Serif,ReaderSize(16))+14;
                ReadFragment(new Rect(5,y,ww-10,height),story,i,Face.Serif,WebInk,new  UnityEngine.Color(.97f,.84f,.42f));
                y+=height+6;
            }
            GUI.EndScrollView();
        }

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
            Reader(new Rect(bx-5,by,bw+10,Mathf.Max(80,body.yMax-by-46)),story,Face.Serif,Cream,WithAlpha(Brass,.39f),WithAlpha(Cream,.16f));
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
