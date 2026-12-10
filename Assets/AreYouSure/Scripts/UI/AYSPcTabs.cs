using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        sealed class PcBrowserTab
        {
            public PcPage page;
            public int channel;
            public AYSBrowserSearchResult result;
            public AYSBrowserArticle article;
            public AYSResearchAuthor researchAuthor;
            public readonly Stack<(PcPage page,int channel,AYSBrowserSearchResult result,AYSBrowserArticle article,Vector2 articleScroll,AYSResearchAuthor researchAuthor)> back=new();
            public readonly Stack<(PcPage page,int channel,AYSBrowserSearchResult result,AYSBrowserArticle article,Vector2 articleScroll,AYSResearchAuthor researchAuthor)> forward=new();
            public Vector2 searchScroll, researchScroll, newsScroll, newsIndexScroll, articleScroll, archiveScroll;
            // Year opened in the Onat archive (0 = none yet).
            public int archiveYear;
            public string researchQuery, researchFilter;
            public bool focusResearchQuery;
        }

        readonly List<PcBrowserTab> pcTabs=new();
        int pcTabIndex=-1, pcFirstVisibleTab;
        PcBrowserTab ActivePcTab=>pcTabIndex>=0?pcTabs[pcTabIndex]:null;
        PcPage pcPage=>ActivePcTab?.page??PcPage.Desktop;
        bool CanPcGoBack=>ActivePcTab is { } tab&&tab.page!=PcPage.Search&&tab.back.Count>0;

        internal void ResetPcBrowser()
        {
            pcTabs.Clear();
            pcTabIndex=-1;
            pcFirstVisibleTab=0;
            pcBrowserMinimized=false;
        }

        void AddPcTab(PcPage page,int channel,AYSBrowserSearchResult result=null,AYSBrowserArticle article=null,AYSResearchAuthor author=null)
        {
            pcTabs.Add(new PcBrowserTab { page=page,channel=channel,result=result,article=article,researchAuthor=author });
            pcFirstVisibleTab=pcTabs.Count-1;
            SelectPcTab(pcTabs.Count-1);
        }

        void SelectPcTab(int index)
        {
            if(index==pcTabIndex)return;
            if(ActivePcTab is { } previous)previous.channel=game.Channel;
            pcTabIndex=index;
            pcBrowserMinimized=false;
            if(game.Channel!=ActivePcTab.channel)game.SelectChannel(ActivePcTab.channel);
            ChangedView(resetReaderScroll:false);
        }

        void ClosePcTab(int index)
        {
            if(pcTabs.Count==1)
            {
                GoPc(PcPage.Desktop,game.Channel);
                return;
            }

            if(index==pcTabIndex)
                SelectPcTab(index+1<pcTabs.Count?index+1:index-1);
            else game.audioRig?.UiTick();

            pcTabs.RemoveAt(index);
            if(index<pcTabIndex)pcTabIndex--;
            if(index<pcFirstVisibleTab)pcFirstVisibleTab--;
        }

        void GoPc(PcPage page,int channel,AYSBrowserSearchResult result=null,AYSBrowserArticle article=null,AYSResearchAuthor author=null)
        {
            if(page==PcPage.Desktop)
            {
                ResetPcBrowser();
                ChangedView();
                return;
            }
            if(ActivePcTab is not { } tab)
            {
                AddPcTab(page,channel,result,article,author);
                return;
            }
            pcBrowserMinimized=false;
            if(page==tab.page&&channel==game.Channel&&result==tab.result&&article==tab.article&&author==tab.researchAuthor)return;
            tab.back.Push((tab.page,game.Channel,tab.result,tab.article,tab.articleScroll,tab.researchAuthor));
            tab.forward.Clear();
            if(game.Channel!=channel)game.SelectChannel(channel);
            tab.page=page;
            tab.channel=channel;
            tab.result=result;
            tab.article=article;
            tab.articleScroll=Vector2.zero;
            tab.researchAuthor=author;
            ChangedView();
        }

        bool PcHistory(int direction)
        {
            var tab=ActivePcTab;
            if(tab==null)return false;
            var from=direction<0?tab.back:tab.forward;
            var to=direction<0?tab.forward:tab.back;
            if(from.Count==0||(direction<0&&!CanPcGoBack))return false;
            to.Push((tab.page,game.Channel,tab.result,tab.article,tab.articleScroll,tab.researchAuthor));
            var target=from.Pop();
            if(game.Channel!=target.channel)game.SelectChannel(target.channel);
            tab.page=target.page;
            tab.channel=target.channel;
            tab.result=target.result;
            tab.article=target.article;
            tab.articleScroll=target.articleScroll;
            tab.researchAuthor=target.researchAuthor;
            ChangedView();
            return true;
        }

        static readonly Color
            BrowserFrameBorder=Color32From(131,133,156),
            BrowserTabBar=Color32From(224,226,240),
            BrowserToolbar=Color32From(250,250,255),
            BrowserTab=Color32From(233,235,247),
            BrowserTabBorder=Color32From(194,197,219),
            BrowserActiveBorder=Color32From(136,128,187),
            BrowserAddress=Color32From(239,240,249),
            BrowserAddressBorder=Color32From(220,221,238),
            BrowserText=Color32From(39,44,65),
            BrowserAccent=Color32From(86,74,145),
            BrowserHover=Color32From(212,215,237),
            BrowserCloseHover=Color32From(247,207,218);

        bool PcChromeButton(Rect area,Icon icon,Color hover,bool enabled=true)
        {
            if(GUI.enabled&&enabled&&area.Contains(Event.current.mousePosition))
                Shape(area,hover,area.height*.5f);
            Glyph(icon,new Rect(area.center.x-8,area.center.y-8,16,16),
                enabled?BrowserText:WithAlpha(BrowserText,.42f));
            return enabled&&Hit(area);
        }

        void PcTabStrip(Rect strip,AYSBrowserContent content)
        {
            const float controlWidth=31, minimumTabWidth=132, maximumTabWidth=208;
            float tabSpace=strip.width-controlWidth;
            bool overflow=pcTabs.Count>Mathf.FloorToInt(tabSpace/minimumTabWidth);
            if(overflow)tabSpace-=2*controlWidth;
            int visible=Mathf.Min(pcTabs.Count,Mathf.Max(1,Mathf.FloorToInt(tabSpace/minimumTabWidth)));
            int lastStart=pcTabs.Count-visible;
            pcFirstVisibleTab=Mathf.Clamp(pcFirstVisibleTab,0,lastStart);

            float slot=Mathf.Min(maximumTabWidth,tabSpace/Mathf.Max(1,visible));
            int clicked=-1, closing=-1;
            for(int i=0;i<visible;i++)
            {
                int index=pcFirstVisibleTab+i;
                var (label,icon)=PcTabLabel(pcTabs[index],content);
                bool selected=index==pcTabIndex;
                var rect=new Rect(strip.x+i*slot+2,strip.y,slot-4,strip.height-(selected?0:4));
                Color surface=selected?BrowserToolbar:
                    GUI.enabled&&rect.Contains(Event.current.mousePosition)?BrowserHover:BrowserTab;
                Color border=selected?BrowserActiveBorder:BrowserTabBorder;
                Shape(rect,border,9);
                Shape(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),surface,8);
                if(selected)
                    Fill(new Rect(rect.x+1,rect.yMax-9,rect.width-2,9),surface);

                var close=new Rect(rect.xMax-27,rect.center.y-11,22,22);
                var tabBody=Rect.MinMaxRect(rect.x,rect.y,close.x,rect.yMax);
                Glyph(icon,new Rect(rect.x+10,rect.center.y-7,14,14),selected?BrowserAccent:BrowserText);
                GUI.Label(new Rect(rect.x+31,rect.y,tabBody.width-35,rect.height),label,
                    Style(Face.Sans,13,BrowserText,selected,TextAnchor.MiddleLeft,false));
                if(PcChromeButton(close,Icon.TabClose,BrowserHover))closing=index;
                if(Hit(tabBody))clicked=index;
            }

            float controlsY=strip.y+1;
            var plus=new Rect(strip.x+visible*slot+3,controlsY,27,27);
            bool add=PcChromeButton(plus,Icon.Plus,BrowserHover);
            if(overflow)
            {
                var previous=new Rect(strip.xMax-2*controlWidth+2,controlsY,27,27);
                var next=new Rect(strip.xMax-controlWidth+2,controlsY,27,27);
                if(PcChromeButton(previous,Icon.Back,BrowserHover,pcFirstVisibleTab>0))pcFirstVisibleTab--;
                if(PcChromeButton(next,Icon.Forward,BrowserHover,pcFirstVisibleTab<lastStart))pcFirstVisibleTab++;
            }
            if(closing>=0)ClosePcTab(closing);
            else if(add)AddPcTab(PcPage.Search,game.Channel);
            else if(clicked>=0)SelectPcTab(clicked);
        }

        (string label,Icon icon) PcTabLabel(PcBrowserTab tab,AYSBrowserContent content) => tab.page switch
        {
            PcPage.ScenarioArticle => ("Materiały lokalne",Icon.Paper),
            PcPage.SearchPlaceholder => (tab.result?.site,tab.result?.icon??Icon.Globe),
            PcPage.ResearchArchive or PcPage.WeatherReport or PcPage.ResearchAuthor => (content.research.brand,Icon.Archive),
            PcPage.WikiArticle => (content.WikiArticleFor(tab.result)?.Title,Icon.Globe),
            PcPage.NewsIndex or PcPage.NewsArticle or PcPage.NewsArchive or PcPage.NewsArchiveEntry or PcPage.NewsWeather => (content.news?.brand,Icon.Feed),
            _ => (content.searchTab,Icon.Search)
        };
    }
}
