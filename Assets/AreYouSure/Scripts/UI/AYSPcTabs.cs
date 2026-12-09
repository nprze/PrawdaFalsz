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
            public readonly Stack<(PcPage page,int channel,AYSBrowserSearchResult result,AYSBrowserArticle article,Vector2 articleScroll)> back=new();
            public readonly Stack<(PcPage page,int channel,AYSBrowserSearchResult result,AYSBrowserArticle article,Vector2 articleScroll)> forward=new();
            public Vector2 readerScroll, searchScroll, researchScroll, wikiScroll, newsScroll, newsIndexScroll, articleScroll, atlasScroll;
            public string researchQuery, researchFilter;
            public bool focusResearchQuery;
        }

        readonly List<PcBrowserTab> pcTabs=new();
        int pcTabIndex=-1, pcFirstVisibleTab;
        PcBrowserTab ActivePcTab=>pcTabIndex>=0?pcTabs[pcTabIndex]:null;
        PcPage pcPage=>ActivePcTab?.page??PcPage.Desktop;
        bool CanPcGoBack=>ActivePcTab is { } tab&&tab.page!=PcPage.Search&&tab.back.Count>0;

        void ResetPcBrowser()
        {
            pcTabs.Clear();
            pcTabIndex=-1;
            pcFirstVisibleTab=0;
            pcBrowserMinimized=false;
        }

        void AddPcTab(PcPage page,int channel,AYSBrowserSearchResult result=null,AYSBrowserArticle article=null)
        {
            pcTabs.Add(new PcBrowserTab { page=page,channel=channel,result=result,article=article });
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

        void GoPc(PcPage page,int channel,AYSBrowserSearchResult result=null,AYSBrowserArticle article=null)
        {
            if(page==PcPage.Desktop)
            {
                ResetPcBrowser();
                ChangedView();
                return;
            }
            if(ActivePcTab is not { } tab)
            {
                AddPcTab(page,channel,result,article);
                return;
            }
            pcBrowserMinimized=false;
            if(page==tab.page&&channel==game.Channel&&result==tab.result&&article==tab.article)return;
            tab.back.Push((tab.page,game.Channel,tab.result,tab.article,tab.articleScroll));
            tab.forward.Clear();
            if(game.Channel!=channel)game.SelectChannel(channel);
            tab.page=page;
            tab.channel=channel;
            tab.result=result;
            tab.article=article;
            tab.articleScroll=Vector2.zero;
            ChangedView();
        }

        bool PcHistory(int direction)
        {
            var tab=ActivePcTab;
            if(tab==null)return false;
            var from=direction<0?tab.back:tab.forward;
            var to=direction<0?tab.forward:tab.back;
            if(from.Count==0||(direction<0&&!CanPcGoBack))return false;
            to.Push((tab.page,game.Channel,tab.result,tab.article,tab.articleScroll));
            var target=from.Pop();
            if(game.Channel!=target.channel)game.SelectChannel(target.channel);
            tab.page=target.page;
            tab.channel=target.channel;
            tab.result=target.result;
            tab.article=target.article;
            tab.articleScroll=target.articleScroll;
            ChangedView();
            return true;
        }

        void PcTabStrip(Rect strip,AYSBrowserContent content)
        {
            const float controlWidth=29, minimumTabWidth=146, maximumTabWidth=203;
            float tabSpace=strip.width-controlWidth;
            bool overflow=pcTabs.Count>Mathf.FloorToInt(tabSpace/minimumTabWidth);
            if(overflow)tabSpace-=2*controlWidth;
            int visible=Mathf.Min(pcTabs.Count,Mathf.Max(1,Mathf.FloorToInt(tabSpace/minimumTabWidth)));
            int lastStart=pcTabs.Count-visible;
            pcFirstVisibleTab=Mathf.Clamp(pcFirstVisibleTab,0,lastStart);

            var hover=new Color(.89f,.91f,.86f);
            var tabFill=new Color(.80f,.85f,.81f);
            var tabBorder=new Color(.43f,.52f,.49f);
            var activeBorder=new Color(.25f,.40f,.38f);
            var closeHover=new Color(.86f,.73f,.66f);
            float slot=Mathf.Min(maximumTabWidth,tabSpace/Mathf.Max(1,visible));
            int clicked=-1, closing=-1;
            for(int i=0;i<visible;i++)
            {
                int index=pcFirstVisibleTab+i;
                var (label,icon)=PcTabLabel(pcTabs[index],content);
                var rect=new Rect(strip.x+i*slot,strip.y,slot-4,strip.height);
                bool selected=index==pcTabIndex;
                bool hovered=rect.Contains(Event.current.mousePosition);
                Shape(rect,selected?activeBorder:tabBorder,4);
                Shape(new Rect(rect.x+1.5f,rect.y+1.5f,rect.width-3,rect.height-3),selected||hovered?hover:tabFill,3);
                Glyph(icon,new Rect(rect.x+8,rect.center.y-8,16,16),DesktopInk);
                var close=new Rect(rect.xMax-25,rect.y+3,21,rect.height-6);
                var tabBody=new Rect(rect.x,rect.y,close.x-rect.x,rect.height);
                GUI.Label(new Rect(rect.x+30,rect.y,tabBody.width-34,rect.height),label,
                    Style(Face.Sans,14,DesktopInk,selected,TextAnchor.MiddleLeft,false));
                if(QuietButton(close,string.Empty,Icon.TabClose,DesktopInk,closeHover))closing=index;
                if(Hit(tabBody))clicked=index;
            }

            var plus=new Rect(strip.x+visible*slot,strip.y,controlWidth-3,strip.height);
            bool add=QuietButton(plus,string.Empty,Icon.Plus,DesktopInk,hover);

            if(overflow)
            {
                var previous=new Rect(strip.xMax-2*controlWidth,strip.y,controlWidth-3,strip.height);
                var next=new Rect(strip.xMax-controlWidth,strip.y,controlWidth-3,strip.height);
                if(QuietButton(previous,string.Empty,Icon.Back,DesktopInk,hover,pcFirstVisibleTab>0))pcFirstVisibleTab--;
                if(QuietButton(next,string.Empty,Icon.Forward,DesktopInk,hover,pcFirstVisibleTab<lastStart))pcFirstVisibleTab++;
            }
            if(closing>=0)ClosePcTab(closing);
            else if(add)AddPcTab(PcPage.Search,game.Channel);
            else if(clicked>=0)SelectPcTab(clicked);
        }

        (string label,Icon icon) PcTabLabel(PcBrowserTab tab,AYSBrowserContent content) => tab.page switch
        {
            PcPage.SearchPlaceholder => (tab.result?.site,tab.result?.icon??Icon.Globe),
            PcPage.ResearchArchive or PcPage.WeatherReport => (content.research.brand,Icon.Archive),
            PcPage.WikiArticle => (content.wiki.brand,Icon.Globe),
            PcPage.NewsIndex or PcPage.NewsArticle => (content.news?.brand,Icon.Feed),
            PcPage.AtlasIndex or PcPage.AtlasArticle => (content.atlas?.brand,Icon.Globe),
            PcPage.Results => (content.archiveButton,Icon.Archive),
            PcPage.Article => (content.articleTab,Icon.Feed),
            PcPage.Document => (content.documentTab,Icon.Paper),
            _ => (content.searchTab,Icon.Search)
        };
    }
}
