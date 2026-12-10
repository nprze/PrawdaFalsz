using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color SearchBackground = new(.075f,.098f,.14f);
        static readonly Color SearchPanel = new(.106f,.139f,.196f);
        static readonly Color SearchBorder = new(.223f,.285f,.357f);
        static readonly Color SearchText = new(.902f,.932f,.963f);
        static readonly Color SearchMuted = new(.647f,.716f,.792f);
        static readonly Color SearchLink = new(.555f,.788f,1f);
        static readonly Color SearchMint = new(.529f,.87f,.788f);

        void PcSearch(Rect view)
        {
            if(pcPage==PcPage.SearchPlaceholder)
            {
                PcSearchPlaceholder(view);
                return;
            }

            Fill(view,SearchBackground);
            var content = BrowserContent;
            var search = content.search;
            const float sidebarWidth = 205, listX = 19, listTop = 80, headingHeight = 28, sectionGap = 16;
            float pageWidth = view.width-17;
            float topicTitleHeight = Mathf.Max(51,Height(search.topicTitle,sidebarWidth-32,Face.System,23,true));
            float topicDescriptionHeight = Mathf.Max(67,Height(search.topicDescription,sidebarWidth-32,Face.System,14));
            var sidebar = new Rect(pageWidth-sidebarWidth-22,88,sidebarWidth,92+topicTitleHeight+topicDescriptionHeight);
            float listWidth = sidebar.x-listX-16;
            float textWidth = listWidth-52;
            int titleSize = ReaderSize(17), descriptionSize = ReaderSize(13);
            float listHeight = 0, sponsoredHeight = 0;
            int sponsorCount = search.sponsoredResults.Length;
            for(int i=0;i<search.Count;i++)
            {
                var result = search.GetResult(i);
                float height = 43+Height(result.title,textWidth,Face.System,titleSize,true)
                    +Height(result.description,textWidth,Face.System,descriptionSize);
                listHeight += height;
                if(i<sponsorCount)sponsoredHeight += height;
            }

            float resultsTop = listTop+(sponsorCount>0?headingHeight+sponsoredHeight+sectionGap:0);
            float listBottom = resultsTop+headingHeight+listHeight-sponsoredHeight;
            float pageHeight = Mathf.Max(view.height,Mathf.Max(listBottom,sidebar.yMax)+11);
            var tab = ActivePcTab;
            tab.searchScroll = BeginPcPageScroll(view,tab.searchScroll,new Rect(0,0,pageWidth,pageHeight), PcDomain.Latarnia);

            const float headerY = 15, headerHeight = 40;
            var logo = new Rect(22,headerY+3,34,34);
            var brand = new GUIContent(search.brand);
            var brandStyle = Style(Face.Sans,29,SearchText,true,TextAnchor.MiddleLeft,false);
            float brandWidth = Mathf.Min(Mathf.Ceil(brandStyle.CalcSize(brand).x)+2,pageWidth*.3f);
            var wordmark = new Rect(logo.xMax+11,headerY,brandWidth,headerHeight);
            float queryX = wordmark.xMax+24;
            float brandHover = PcHover(PcBrandHover,Rect.MinMaxRect(logo.x,headerY,wordmark.xMax,wordmark.yMax),4f);
            if (brandHover > 0)
            {
                float diameter = logo.width + 20 * brandHover;
                var ring = new Rect(logo.center.x - diameter * .5f, logo.center.y - diameter * .5f, diameter, diameter);
                Shape(ring,WithAlpha(SearchMint,.72f*brandHover),diameter*.5f);
                Shape(new Rect(ring.x+1.5f,ring.y+1.5f,diameter-3,diameter-3),SearchBackground,(diameter-3)*.5f);
            }
            Shape(logo,Color.Lerp(SearchMint,Color.white,.25f*brandHover),8);
            Glyph(Icon.Search,new Rect(logo.x+7,logo.y+7,20,20),SearchBackground);
            GUI.Label(wordmark,brand,Style(Face.Sans,29,Color.Lerp(SearchText,SearchMint,brandHover),true,TextAnchor.MiddleLeft,false));

            var query = new Rect(queryX,headerY+1,pageWidth-queryX-22,headerHeight-2);
            Shape(query,SearchBorder,12);
            Shape(new Rect(query.x+1,query.y+1,query.width-2,query.height-2),SearchPanel,11);
            Glyph(Icon.Search,new Rect(query.x+13,query.y+10,18,18),SearchMint);
            Text(new Rect(query.x+41,query.y,query.width-52,query.height),search.query,Face.System,16,SearchText,false,TextAnchor.MiddleLeft);
            Rule(22,68,pageWidth-44,SearchBorder);

            Shape(sidebar,SearchPanel,12);
            var badge = new Rect(sidebar.x+15,sidebar.y+15,30,30);
            Shape(badge,SearchBackground,8);
            Glyph(Icon.Globe,new Rect(badge.x+6,badge.y+6,18,18),SearchMint);
            float inset = sidebar.x+16;
            Text(new Rect(inset,sidebar.y+57,sidebarWidth-32,topicTitleHeight),search.topicTitle,Face.System,23,SearchText,true);
            Rule(inset,sidebar.y+66+topicTitleHeight,sidebarWidth-32,SearchBorder);
            Text(new Rect(inset,sidebar.y+79+topicTitleHeight,sidebarWidth-32,topicDescriptionHeight),
                search.topicDescription,Face.System,14,SearchMuted);

            if(sponsorCount>0)
            {
                Shape(new Rect(listX,listTop,listWidth,headingHeight+sponsoredHeight),WithAlpha(SearchPanel,.55f),8);
                Text(new Rect(listX+8,listTop,listWidth-16,headingHeight),search.sponsoredHeading,
                    Face.System,15,SearchMint,true,TextAnchor.MiddleLeft);
            }
            Text(new Rect(listX+8,resultsTop,listWidth-16,headingHeight),search.resultsHeading,
                Face.System,15,SearchText,true,TextAnchor.MiddleLeft);

            AYSBrowserSearchResult clicked = null;
            float y = listTop+headingHeight;
            for(int i=0;i<search.Count;i++)
            {
                if(i==sponsorCount)y = resultsTop+headingHeight;
                var result = search.GetResult(i);
                string title = result.title, description = result.description;
                string address = result.destination switch
                {
                    AYSBrowserSearchDestination.Pikiwedia => content.WikiArticleFor(result)?.address,
                    AYSBrowserSearchDestination.ResearchArchive => content.research.address,
                    AYSBrowserSearchDestination.LocalNews when content.news => content.news.address,
                    _ => result.address
                };
                float titleHeight = Height(title,textWidth,Face.System,titleSize,true);
                float descriptionHeight = Height(description,textWidth,Face.System,descriptionSize);

                var tile = new Rect(listX+4,y+11,27,27);
                Shape(tile,SearchPanel,7);
                Glyph(result.icon,new Rect(tile.x+6,tile.y+6,15,15),SearchMint);
                float textX = listX+40;
                Text(new Rect(textX,y+5,textWidth,18),result.site,Face.System,13,SearchText,true);
                Text(new Rect(textX,y+22,textWidth,17),address,Face.Mono,11,SearchMuted);
                float titleY = y+40;
                var titleSizeOnPage = Style(Face.System,titleSize,SearchLink,true,TextAnchor.UpperLeft,false)
                    .CalcSize(new GUIContent(title));
                var titleLink = new Rect(textX,titleY,Mathf.Min(textWidth,titleSizeOnPage.x),
                    Mathf.Min(titleHeight,titleSizeOnPage.y));
                float hover = PcHover(i,titleLink,8f);
                Text(new Rect(textX,titleY,textWidth,titleHeight),title,Face.System,titleSize,
                    Color.Lerp(SearchLink,SearchMint,hover),true);
                Fill(new Rect(textX,titleLink.yMax,titleLink.width*hover,1),WithAlpha(SearchMint,hover));
                Text(new Rect(textX,titleY+titleHeight,textWidth,descriptionHeight),description,Face.System,descriptionSize,SearchMuted);
                float rowEnd = titleY+titleHeight+descriptionHeight+2;
                Rule(textX,rowEnd,textWidth,SearchBorder);
                if(Hit(titleLink))
                {
                    clicked = result;
                    NoteSearchClick(i<sponsorCount);
                }
                y = rowEnd+1;
            }
            GUI.EndScrollView();
            if(clicked!=null)
            {
                var target = clicked.destination switch
                {
                    AYSBrowserSearchDestination.Pikiwedia => PcPage.WikiArticle,
                    AYSBrowserSearchDestination.ResearchArchive => PcPage.ResearchArchive,
                    AYSBrowserSearchDestination.LocalNews when content.news && content.news.articles.Length>0 => PcPage.NewsIndex,
                    AYSBrowserSearchDestination.LocalNews when content.news => PcPage.NewsArticle,
                    _ => PcPage.SearchPlaceholder
                };
                if(target==PcPage.NewsArticle)tab.newsScroll = Vector2.zero;
                GoPc(target,game.Channel,target is PcPage.WikiArticle or PcPage.SearchPlaceholder ? clicked : null);
            }
        }

        void PcSearchPlaceholder(Rect r)
        {
            var tab = ActivePcTab;
            var result = tab.result;
            if(result==null)return;
            var artwork = result.pageArtwork;
            if(artwork)
            {
                // The first 54 pixels of the Fluff mockups (1080 px tall) contain their own browser bar.
                const float pageHeightRatio = (1080f-54f)/1080f;
                Fill(r,Color.white);
                float width = r.width-17;
                float height = width*artwork.height/artwork.width*pageHeightRatio;
                tab.articleScroll = BeginPcPageScroll(r,tab.articleScroll,
                    new Rect(0,0,width,Mathf.Max(r.height,height)),PcDomain.Latarnia);
                GUI.DrawTextureWithTexCoords(new Rect(0,0,width,height),artwork,new Rect(0,0,1,pageHeightRatio));
                GUI.EndScrollView();
                return;
            }

            Fill(r,SearchBackground);
            var content = BrowserContent;
            var card = new Rect(r.center.x-207,r.center.y-114,414,228);
            Shape(card,SearchPanel,14);
            var tile = new Rect(card.x+24,card.y+22,35,35);
            var brand = new Rect(card.x+70,card.y+21,card.width-94,21);
            float brandHover = PcHover(PcBrandHover,Rect.MinMaxRect(tile.x,tile.y,brand.xMax,tile.yMax));
            Shape(tile,Color.Lerp(SearchBackground,SearchMint,brandHover),8);
            Glyph(result.icon,new Rect(tile.x+9,tile.y+9,17,17),Color.Lerp(SearchMint,SearchBackground,brandHover));
            Text(brand,result.site,Face.System,16,Color.Lerp(SearchText,SearchMint,brandHover),true);
            Text(new Rect(card.x+70,card.y+42,card.width-94,18),result.address,Face.Mono,11,SearchMuted);
            Rule(card.x+24,card.y+75,card.width-48,SearchBorder);
            Text(new Rect(card.x+24,card.y+91,card.width-48,34),content.unavailableTitle,Face.System,24,SearchText,true);
            Text(new Rect(card.x+24,card.y+128,card.width-48,43),result.title,Face.System,15,SearchMuted);
            var back = new Rect(card.x+24,card.yMax-51,155,32);
            Shape(back,Color.Lerp(SearchBackground,SearchBorder,PcHover(0,back)*.75f),5);
            if(QuietButton(back,content.returnToResults,Icon.Back,SearchMint,SearchBorder))PcHistory(-1);
        }
    }
}
