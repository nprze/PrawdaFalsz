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
        static readonly Color SearchMint = new(.529f,.87f,.788f);

        static readonly Color SearchPaper = Color32From(253,253,253);
        static readonly Color SearchSponsorGray = Color32From(119,119,119);
        static readonly Color SearchTopicBlue = Color32From(204,235,250);
        static readonly Color SearchTitleHover = Color32From(64,55,184);

        void PcSearch(Rect view)
        {
            if(pcPage==PcPage.SearchPlaceholder)
            {
                PcSearchPlaceholder(view);
                return;
            }

            var content = BrowserContent;
            var search = content.search;
            float pageWidth = view.width-17;
            if(pageWidth<=0)return;
            float scale = pageWidth/1920f;
            float Px(float value) => value*scale;
            int FontSize(float value) => Mathf.Max(1,Mathf.RoundToInt(Px(value)));

            float left = Px(108), top = Px(259), gutter = Px(38), panelWidth = Px(456);
            float listWidth = Px(1252), textX = left+Px(118), textWidth = listWidth-Px(162);
            int titleSize = ReaderSize(FontSize(36)), descriptionSize = ReaderSize(FontSize(25));
            int metadataSize = ReaderSize(FontSize(22)), topicTitleSize = FontSize(62);
            int topicDescriptionSize = ReaderSize(FontSize(32));
            float metadataHeight = Mathf.Ceil(metadataSize*1.35f)+Px(2);
            float ResultHeight(float titleHeight,float descriptionHeight) =>
                Mathf.Max(Px(156),titleHeight+metadataHeight+descriptionHeight+Px(42));

            float topicTitleWidth = panelWidth-Px(42);
            float naturalTitleWidth = Style(Face.Sans,topicTitleSize,Color.black,true,TextAnchor.UpperLeft,false)
                .CalcSize(new GUIContent(search.topicTitle)).x;
            if(naturalTitleWidth>topicTitleWidth)
                topicTitleSize = Mathf.Max(FontSize(48),Mathf.FloorToInt(topicTitleSize*(topicTitleWidth-1)/naturalTitleWidth));
            float topicTitleHeight = Height(search.topicTitle,topicTitleWidth,Face.Sans,topicTitleSize,true);
            float topicDescriptionHeight = Height(search.topicDescription,panelWidth-Px(80),Face.Sans,topicDescriptionSize);
            float topicHeight = Mathf.Max(Px(565),Px(190)+topicTitleHeight+topicDescriptionHeight+Px(36));
            var topic = new Rect(left+listWidth+gutter,top,panelWidth,topicHeight);

            int sponsorCount = search.sponsoredResults.Length;
            float sponsorHeight = sponsorCount>0?Px(108):0, resultsHeight = 0;
            for(int i=0;i<search.Count;i++)
            {
                var result = search.GetResult(i);
                float height = ResultHeight(Height(result.title,textWidth,Face.Sans,titleSize,true),
                    Height(result.description,textWidth,Face.Sans,descriptionSize));
                if(i<sponsorCount)sponsorHeight+=height;
                else resultsHeight+=height;
            }

            float resultsTop = top+sponsorHeight+(sponsorCount>0?Px(24):0);
            float pageHeight = Mathf.Max(view.height,Mathf.Max(topic.yMax,resultsTop+Px(72)+resultsHeight)+Px(42));
            Fill(view,SearchPaper);
            var tab = ActivePcTab;
            tab.searchScroll = BeginPcPageScroll(view,tab.searchScroll,new Rect(0,0,pageWidth,pageHeight),PcDomain.Latarnia);

            DrawSearchHeader(search,pageWidth,scale,FontSize(30));
            DrawSearchTopic(search,topic,scale,topicTitleSize,topicDescriptionSize,topicTitleHeight,topicDescriptionHeight);

            int headingSize = FontSize(36);
            if(sponsorCount>0)
            {
                var sponsored = new Rect(left,top,listWidth,sponsorHeight);
                DrawSearchArtwork(search.sponsoredPanelArtwork,sponsored,SearchSponsorGray,Px(52));
                Text(new Rect(left+Px(44),top+Px(29),listWidth-Px(88),Px(58)),search.sponsoredHeading,
                    Face.Sans,headingSize,Color.white,true);
            }
            Text(new Rect(left+Px(44),resultsTop,listWidth-Px(88),Px(58)),search.resultsHeading,
                Face.Sans,headingSize,Color.black,true);

            AYSBrowserSearchResult clicked = null;
            float y = top+Px(108);
            for(int i=0;i<search.Count;i++)
            {
                if(i==sponsorCount)y = resultsTop+Px(72);
                bool sponsored = i<sponsorCount;
                var result = search.GetResult(i);
                string address = result.destination switch
                {
                    AYSBrowserSearchDestination.Pikiwedia => content.WikiArticleFor(result)?.address,
                    AYSBrowserSearchDestination.ResearchArchive => content.research?.address,
                    AYSBrowserSearchDestination.LocalNews when content.news => content.news.address,
                    _ => result.address
                };

                if(sponsored && i>0)
                    Fill(new Rect(left+Px(40),y-Px(30),listWidth-Px(96),Px(4)),SearchPaper);
                var icon = new Rect(left+Px(44),y+Px(2),Px(55),Px(55));
                var artwork = sponsored
                    ? (i%2==0?search.sponsoredIconArtwork:search.secondarySponsoredIconArtwork)
                    : search.resultIconArtwork;
                if(artwork)GUI.DrawTexture(icon,artwork,ScaleMode.ScaleToFit);
                else Glyph(result.icon,icon,sponsored?Color.white:Color.black);

                float titleHeight = Height(result.title,textWidth,Face.Sans,titleSize,true);
                float descriptionHeight = Height(result.description,textWidth,Face.Sans,descriptionSize);
                Color titleColor = sponsored?Color.white:Color.black;
                Color hoverColor = sponsored?SearchTopicBlue:SearchTitleHover;
                float labelWidth = Style(Face.Sans,titleSize,titleColor,true,TextAnchor.UpperLeft,false)
                    .CalcSize(new GUIContent(result.title)).x;
                var titleLink = new Rect(textX,y,Mathf.Min(textWidth,labelWidth),titleHeight);
                float hover = PcHover(i,titleLink,8f);
                Text(new Rect(textX,y,textWidth,titleHeight),result.title,Face.Sans,titleSize,
                    Color.Lerp(titleColor,hoverColor,hover),true);
                Fill(new Rect(textX,titleLink.yMax-1,titleLink.width*hover,1),WithAlpha(hoverColor,hover));

                float metadataY = y+titleHeight;
                string metadata = string.IsNullOrEmpty(address)?result.site:result.site+"  ·  "+address;
                var metadataColor = sponsored?Color.white:Color32From(77,83,91);
                Text(new Rect(textX,metadataY,textWidth,metadataHeight),metadata,Face.Sans,metadataSize,metadataColor);
                Text(new Rect(textX,metadataY+metadataHeight,textWidth,descriptionHeight),
                    result.description,Face.Sans,descriptionSize,titleColor);

                if(Hit(titleLink))
                {
                    clicked = result;
                    NoteSearchClick(sponsored);
                }
                y+=ResultHeight(titleHeight,descriptionHeight);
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

        void DrawSearchHeader(AYSBrowserSearchContent search,float pageWidth,float scale,int querySize)
        {
            var logo = new Rect(108*scale,24*scale,794*scale,183*scale);
            var logoArea = new Rect(logo.x,54*scale,logo.width,133*scale);
            float hover = PcHover(PcBrandHover,logoArea,6f);
            if(search.logoArtwork)
            {
                logo.y-=5*scale*hover;
                GUI.DrawTexture(logo,search.logoArtwork,ScaleMode.ScaleToFit);
            }
            else
            {
                Shape(logoArea,Color.Lerp(SearchTitleHover,Color32From(52,119,182),hover),logoArea.height*.5f);
                Text(logoArea,search.brand,Face.Sans,Mathf.RoundToInt(88*scale),Color.white,true,TextAnchor.MiddleCenter);
            }

            var query = new Rect(1190*scale,89*scale,664*scale,64*scale);
            float border = 4*scale;
            Shape(query,Color.black,query.height*.5f);
            Shape(new Rect(query.x+border,query.y+border,query.width-2*border,query.height-2*border),
                SearchPaper,query.height*.5f-border);
            Glyph(Icon.Search,new Rect(query.x+20*scale,query.y+6*scale,54*scale,54*scale),Color.black);
            Text(new Rect(query.x+102*scale,query.y,query.width-122*scale,query.height),
                search.query,Face.Sans,querySize,Color.black,false,TextAnchor.MiddleLeft);
            Fill(new Rect(108*scale,221*scale,pageWidth-174*scale,border),Color.black);
        }

        void DrawSearchTopic(AYSBrowserSearchContent search,Rect topic,float scale,int titleSize,int descriptionSize,
            float titleHeight,float descriptionHeight)
        {
            DrawSearchArtwork(search.topicPanelArtwork,topic,SearchTopicBlue,52*scale);
            var globe = new Rect(topic.x+21*scale,topic.y+30*scale,76*scale,76*scale);
            if(search.topicIconArtwork)GUI.DrawTexture(globe,search.topicIconArtwork,ScaleMode.ScaleToFit);
            else Glyph(Icon.Globe,globe,Color.black);
            float titleY = topic.y+121*scale;
            Text(new Rect(globe.x,titleY,topic.width-42*scale,titleHeight),search.topicTitle,Face.Sans,titleSize,Color.black,true);
            float ruleY = titleY+titleHeight+20*scale;
            Fill(new Rect(globe.x,ruleY,topic.width-42*scale,4*scale),Color.black);
            Text(new Rect(topic.x+40*scale,ruleY+28*scale,topic.width-80*scale,descriptionHeight),
                search.topicDescription,Face.Sans,descriptionSize,Color.black);
        }

        static void DrawSearchArtwork(Texture2D artwork,Rect area,Color fallback,float radius)
        {
            if(artwork)GUI.DrawTexture(area,artwork,ScaleMode.StretchToFill);
            else Shape(area,fallback,radius);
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
