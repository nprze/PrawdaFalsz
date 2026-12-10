using System;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        const string ResearchQueryControl = "KronikiSearch";
        static readonly Color ResearchPaper = Color32From(253,253,253);
        static readonly Color ResearchLink = Color32From(0,69,166);
        static readonly Color ResearchBorder = Color32From(117,117,117);
        static readonly Color ResearchMuted = Color32From(72,79,87);

        void PcResearchPage(Rect view)
        {
            var research = BrowserContent.research;
            float scale = Mathf.Clamp(view.width / 1920f, .5f, .85f);
            Fill(view,ResearchPaper);
            var masthead = PcResearchMasthead(view,research,scale);
            var body = Rect.MinMaxRect(view.x,view.y+masthead.height,view.xMax,view.yMax);
            var tab = ActivePcTab;

            if (pcPage is PcPage.WeatherReport or PcPage.ResearchAuthor)
            {
                if (masthead.home || masthead.search)
                {
                    if (masthead.home) ResetResearchSearch(tab);
                    tab.researchScroll = Vector2.zero;
                    tab.focusResearchQuery = masthead.search;
                    GoPc(PcPage.ResearchArchive,game.Channel);
                }
                else if (pcPage == PcPage.ResearchAuthor) PcResearchAuthor(body,research,scale);
                else PcWeatherReport(body,research,scale);
                return;
            }

            if (masthead.home) ResetResearchSearch(tab);
            if (masthead.search)
            {
                tab.researchScroll = Vector2.zero;
                tab.focusResearchQuery = true;
            }
            PcResearchResults(body,research,scale);
        }

        static void ResetResearchSearch(PcBrowserTab tab)
        {
            tab.researchQuery = null;
            tab.researchFilter = null;
            tab.researchScroll = Vector2.zero;
        }

        void PcResearchResults(Rect view,AYSResearchArchiveContent research,float scale)
        {
            var tab = ActivePcTab;
            float width = view.width-17, x = 108*scale;
            float contentWidth = width-2*x, bulletWidth = 31*scale;
            float textWidth = contentWidth-bulletWidth;
            int titleSize = Mathf.RoundToInt(50*scale), rowSize = Mathf.RoundToInt(33*scale);
            int formSize = Mathf.RoundToInt(38*scale);
            float titleY = 76*scale;
            float titleHeight = Height(research.resultsHeading,contentWidth,Face.Sans,titleSize,true);
            float formY = titleY+titleHeight+39*scale;
            float categoryTextWidth = contentWidth*.27f-96*scale;
            float formHeight = Mathf.Max(81*scale,Mathf.Max(
                Height(research.categoryLabel,categoryTextWidth,Face.Sans,formSize),
                Height(research.searchButton,contentWidth*.145f-24*scale,Face.Sans,formSize,true))+20*scale);
            float rowsY = formY+formHeight+44*scale;
            float rowGap = 16*scale;
            string query = tab.researchFilter;
            bool showAll = string.IsNullOrEmpty(query) || string.Equals(query,research.defaultQuery,StringComparison.OrdinalIgnoreCase);
            bool showFallback = research.results.Length == 0 && research.fallbackReport;
            float listHeight = 0;
            if (showFallback)
                listHeight = ResearchResultLayout(research.fallbackReport.title,null,textWidth,rowSize,12*scale).height+rowGap;
            foreach (var result in research.results)
                if (ResearchResultMatches(result,query,showAll))
                    listHeight += ResearchResultLayout(result.label,result.qualifier,textWidth,rowSize,12*scale).height+rowGap;

            bool noResults = listHeight==0;
            if (noResults) listHeight = Height(research.noResults,textWidth,Face.Sans,rowSize);
            float height = rowsY+listHeight+64*scale;
            tab.researchScroll = BeginPcPageScroll(view,tab.researchScroll,
                new Rect(0,0,width,Mathf.Max(view.height,height)), PcDomain.ArchiwumNaukiDoliny);
            Text(new Rect(x,titleY,contentWidth,titleHeight),research.resultsHeading,Face.Sans,titleSize,Color.black,true);

            bool search = ResearchSearchForm(new Rect(x,formY,contentWidth,formHeight),research,tab,scale);
            float y = rowsY;
            AYSBrowserArticle opened = null;
            if (showFallback && ResearchResultRow(0,x,y,bulletWidth,textWidth,rowSize,scale,
                research.fallbackReport.title,null,true,out _))
                opened = research.fallbackReport;

            for (int i=0;i<research.results.Length;i++)
            {
                var result = research.results[i];
                if (!ResearchResultMatches(result,query,showAll)) continue;
                if (ResearchResultRow(i,x,y,bulletWidth,textWidth,rowSize,scale,result.label,result.qualifier,result.article,
                    out float rowHeight))
                    opened = result.article;
                y += rowHeight+rowGap;
            }
            if (noResults)
                Text(new Rect(x,y,contentWidth,listHeight),research.noResults,Face.Sans,rowSize,Color.black);
            GUI.EndScrollView();

            if (search)
            {
                tab.researchFilter = tab.researchQuery?.Trim();
                tab.researchScroll = Vector2.zero;
                GUI.FocusControl(null);
            }
            if (opened)
                GoPc(PcPage.WeatherReport,game.Channel,article:showFallback ? null : opened);
        }

        static bool ResearchResultMatches(AYSResearchResult result,string query,bool showAll) =>
            showAll ||
            (result.label?.IndexOf(query,StringComparison.OrdinalIgnoreCase) ?? -1) >= 0 ||
            (result.qualifier?.IndexOf(query,StringComparison.OrdinalIgnoreCase) ?? -1) >= 0;

        bool ResearchSearchForm(Rect form,AYSResearchArchiveContent research,PcBrowserTab tab,float scale)
        {
            var queryField = new Rect(form.x,form.y,form.width*.585f,form.height);
            var category = new Rect(queryField.xMax,form.y,form.width*.27f,form.height);
            var button = Rect.MinMaxRect(category.xMax,form.y,form.xMax,form.yMax);
            int size = Mathf.RoundToInt(38*scale);
            float border = 4*scale;
            var input = new Rect(queryField.x+31*scale,form.y+border,queryField.width-55*scale,form.height-2*border);
            var categoryLabel = new Rect(category.x+24*scale,form.y,category.width-96*scale,form.height);
            float hover = PcHover(-3,button);
            Fill(button,Color.Lerp(ResearchPaper,new Color(.90f,.93f,.97f),hover));
            Stroke(form,ResearchBorder,border);
            Fill(new Rect(queryField.xMax,form.y,border,form.height),ResearchBorder);
            Stroke(button,Color.black,border);
            Text(categoryLabel,research.categoryLabel,Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft);
            var arrow = new Rect(category.xMax-65*scale,category.center.y-15.5f*scale,48*scale,31*scale);
            if (research.categoryIcon) DrawGlyphTexture(research.categoryIcon,arrow,Color.white);

            tab.researchQuery ??= research.defaultQuery ?? string.Empty;
            bool submit = Event.current.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == ResearchQueryControl &&
                Event.current.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            if (submit) Event.current.Use();
            var settings = GUI.skin.settings;
            Color previousCursorColor = settings.cursorColor;
            settings.cursorColor = Color.black;
            try
            {
                GUI.SetNextControlName(ResearchQueryControl);
                tab.researchQuery = GUI.TextField(input,tab.researchQuery,Style(Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft,false));
            }
            finally
            {
                settings.cursorColor = previousCursorColor;
            }
            if (tab.focusResearchQuery && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl(ResearchQueryControl);
                tab.focusResearchQuery = false;
            }
            Text(new Rect(button.x+12*scale,button.y,button.width-24*scale,button.height),
                research.searchButton,Face.Sans,size,Color.black,true,TextAnchor.MiddleCenter);
            return Hit(button) || submit;
        }

        (Rect title,Rect qualifier,float height) ResearchResultLayout(string label,string qualifier,float width,int size,float gap)
        {
            var style = Style(Face.Sans,size,Color.black,false,TextAnchor.UpperLeft,false);
            var labelSize = style.CalcSize(new GUIContent(label));
            float titleWidth = Mathf.Min(width,Mathf.Ceil(labelSize.x)+2);
            float titleHeight = Height(label,titleWidth,Face.Sans,size);
            var title = new Rect(0,0,titleWidth,titleHeight);
            if (string.IsNullOrEmpty(qualifier)) return (title,default,titleHeight);

            float qualifierWidth = Mathf.Ceil(style.CalcSize(new GUIContent(qualifier)).x)+2;
            bool inline = label?.Contains('\n')!=true && titleWidth+gap+qualifierWidth<=width;
            float qualifierX = inline ? titleWidth+gap : 0;
            float qualifierY = inline ? 0 : titleHeight+gap*.5f;
            qualifierWidth = Mathf.Min(qualifierWidth,width-qualifierX);
            float qualifierHeight = Height(qualifier,qualifierWidth,Face.Sans,size);
            var note = new Rect(qualifierX,qualifierY,qualifierWidth,qualifierHeight);
            return (title,note,Mathf.Max(titleHeight,note.yMax));
        }

        bool ResearchResultRow(int index,float x,float y,float bulletWidth,float textWidth,int size,float scale,
            string label,string qualifier,bool isLink,out float height)
        {
            var row = ResearchResultLayout(label,qualifier,textWidth,size,12*scale);
            height = row.height;
            Text(new Rect(x,y,bulletWidth,row.title.height),BrowserContent.bullet,Face.Sans,size,Color.black);
            var offset = new Vector2(x+bulletWidth,y);
            var link = row.title;
            link.position += offset;
            float hover = isLink ? PcHover(index,link,7f) : 0;
            Text(link,label,Face.Sans,size,isLink?ResearchLink:Color.black);
            if (hover>0)
                Fill(new Rect(link.x,link.yMax-2,link.width*hover,scale*2),ResearchLink);
            if (!string.IsNullOrEmpty(qualifier))
            {
                var note = row.qualifier;
                note.position += offset;
                Text(note,qualifier,Face.Sans,size,ResearchMuted);
            }
            return isLink && Hit(link);
        }

        void PcWeatherReport(Rect view,AYSResearchArchiveContent research,float scale)
        {
            var tab = ActivePcTab;
            var publication = tab.article ? tab.article : research.fallbackReport;
            if (!publication) return;

            var result = Array.Find(research.results,item=>item.article==publication);
            var authors = result?.authors;
            if(authors==null && publication==research.fallbackReport)authors=research.fallbackAuthors;
            float width = view.width-17, x = 108*scale;
            float columnWidth = Mathf.Min(width-2*x,1260*scale);
            int titleSize = Mathf.RoundToInt(54*scale);
            int dateSize = Mathf.RoundToInt(31*scale);
            int bodySize = Mathf.RoundToInt(30*scale);
            int authorSize = Mathf.RoundToInt(30*scale);
            float titleY = 59*scale;
            const string authorSeparator = ", ";
            var authorStyle = Style(Face.Sans,authorSize,ResearchLink,false,TextAnchor.UpperLeft,false);
            var labelStyle = Style(Face.Sans,authorSize,Color.black,true,TextAnchor.UpperLeft,false);
            float separatorWidth = Mathf.Ceil(authorStyle.CalcSize(new GUIContent(authorSeparator)).x)+2;
            float separatorHeight = Height(authorSeparator,separatorWidth,Face.Sans,authorSize);
            Rect authorLabel = default;
            Rect[] authorNames = Array.Empty<Rect>();
            if(authors is { Length: >0 })
            {
                float authorY = 38*scale;
                float labelWidth = Mathf.Min(columnWidth,Mathf.Ceil(labelStyle.CalcSize(new GUIContent(research.authorsLabel)).x)+2);
                authorLabel = new Rect(x,authorY,labelWidth,Height(research.authorsLabel,labelWidth,Face.Sans,authorSize,true));
                float nameX = authorLabel.xMax+8*scale;
                float nameY = authorY, right = x+columnWidth, lineBottom = authorLabel.yMax;
                authorNames = new Rect[authors.Length];
                for(int i=0;i<authors.Length;i++)
                {
                    float suffixWidth = i+1<authors.Length ? separatorWidth : 0;
                    string name = authors[i].name;
                    float nameWidth = Mathf.Min(columnWidth-suffixWidth,
                        Mathf.Ceil(authorStyle.CalcSize(new GUIContent(name)).x)+2);
                    if(nameX>x && nameX+nameWidth+suffixWidth>right)
                    {
                        nameX = x;
                        nameY = lineBottom+5*scale;
                    }
                    var nameArea = new Rect(nameX,nameY,nameWidth,Height(name,nameWidth,Face.Sans,authorSize));
                    authorNames[i] = nameArea;
                    lineBottom = Mathf.Max(lineBottom,nameArea.yMax);
                    nameX += nameWidth+suffixWidth;
                }
                titleY = lineBottom+22*scale;
            }

            float titleHeight = Height(publication.title,columnWidth,Face.Sans,titleSize,true);
            float metaY = titleY+titleHeight+16*scale;
            string date = tab.article ? result?.date : research.reportMetadata;
            float dateHeight = string.IsNullOrEmpty(date) ? 0 : Height(date,columnWidth,Face.Sans,dateSize);
            string byline = tab.article || authors is { Length: >0 } ? null : research.reportAuthor;
            float authorHeight = string.IsNullOrEmpty(byline) ? 0 : Height(byline,columnWidth,Face.Sans,authorSize,true);
            float bodyY = metaY+dateHeight+authorHeight+20*scale;
            float paragraphGap = 18*scale, headingGap = 8*scale;
            float ParagraphHeight(string text,bool bold=false) =>
                string.IsNullOrEmpty(text) ? 0 : Height(text,columnWidth,Face.Sans,bodySize,bold);

            float leadHeight = ParagraphHeight(publication.lead,true);
            float height = bodyY+60*scale;
            if (leadHeight>0) height += leadHeight+paragraphGap;
            foreach (var section in publication.sections)
            {
                float headingHeight = ParagraphHeight(section.heading,true);
                float bodyHeight = ParagraphHeight(section.body);
                if (headingHeight>0) height += headingHeight+headingGap;
                if (bodyHeight>0) height += bodyHeight+paragraphGap;
            }

            tab.articleScroll = BeginPcPageScroll(view,tab.articleScroll,new Rect(0,0,width,Mathf.Max(view.height,height)),
                PcDomain.ArchiwumNaukiDoliny);
            AYSResearchAuthor clickedAuthor = null;
            if(authorNames.Length>0)
            {
                Text(authorLabel,research.authorsLabel,Face.Sans,authorSize,Color.black,true);
                for(int i=0;i<authorNames.Length;i++)
                {
                    var name = authorNames[i];
                    Text(name,authors[i].name,Face.Sans,authorSize,ResearchLink);
                    if(GUI.enabled && name.Contains(Event.current.mousePosition))
                        Rule(name.x,name.yMax-2,name.width,ResearchLink);
                    if(Hit(name))clickedAuthor = authors[i];
                    if(i+1<authorNames.Length)
                    {
                        var comma = new Rect(name.xMax,name.yMax-separatorHeight,separatorWidth,separatorHeight);
                        Text(comma,authorSeparator,Face.Sans,authorSize,Color.black);
                    }
                }
            }
            Text(new Rect(x,titleY,columnWidth,titleHeight),publication.title,Face.Sans,titleSize,Color.black,true);
            Text(new Rect(x,metaY,columnWidth,authorHeight),byline,Face.Sans,authorSize,Color.black,true);
            Text(new Rect(x,metaY+authorHeight,columnWidth,dateHeight),date,Face.Sans,dateSize,ResearchMuted);

            float y = bodyY;
            if (leadHeight>0)
            {
                Text(new Rect(x,y,columnWidth,leadHeight),publication.lead,Face.Sans,bodySize,Color.black,true);
                y += leadHeight+paragraphGap;
            }
            foreach (var section in publication.sections)
            {
                float headingHeight = ParagraphHeight(section.heading,true);
                if (headingHeight>0)
                {
                    Text(new Rect(x,y,columnWidth,headingHeight),section.heading,Face.Sans,bodySize,Color.black,true);
                    y += headingHeight+headingGap;
                }
                float bodyHeight = ParagraphHeight(section.body);
                if (bodyHeight>0)
                {
                    Text(new Rect(x,y,columnWidth,bodyHeight),section.body,Face.Sans,bodySize,Color.black);
                    y += bodyHeight+paragraphGap;
                }
            }
            GUI.EndScrollView();
            if(clickedAuthor!=null)GoPc(PcPage.ResearchAuthor,game.Channel,author:clickedAuthor);
        }

        void PcResearchAuthor(Rect view,AYSResearchArchiveContent research,float scale)
        {
            var tab = ActivePcTab;
            var author = tab.researchAuthor;
            if(author==null)return;

            float width = view.width-17, x = 108*scale, titleY = 59*scale;
            float columnWidth = Mathf.Min(width-2*x,1260*scale);
            bool canReturn = tab.back.TryPeek(out var previousPage) && previousPage.page==PcPage.WeatherReport;
            Rect back = default;
            if(canReturn)
            {
                var buttonStyle = Style(Face.Sans,14,ResearchLink,true,TextAnchor.MiddleLeft,false);
                float buttonWidth = Mathf.Min(columnWidth,Mathf.Ceil(buttonStyle.CalcSize(new GUIContent(research.returnToArticle)).x)+44);
                float buttonHeight = Mathf.Max(30,Height(research.returnToArticle,buttonWidth-32,Face.Sans,14,true)+8);
                back = new Rect(x,14*scale,buttonWidth,buttonHeight);
                titleY = back.yMax+20*scale;
            }
            float bulletWidth = 31*scale, gap = 12*scale;
            int titleSize = Mathf.RoundToInt(56*scale);
            int headingSize = Mathf.RoundToInt(38*scale);
            int bodySize = Mathf.RoundToInt(29*scale);
            float titleHeight = Height(author.name,columnWidth,Face.Sans,titleSize,true);
            float headingY = titleY+titleHeight+20*scale;
            float headingHeight = Height(research.authorArticlesHeading,columnWidth,Face.Sans,headingSize,true);
            float listY = headingY+headingHeight+gap;
            float height = listY+36*scale;
            foreach(var title in author.previousArticles)
                height += Height(title,columnWidth-bulletWidth,Face.Sans,bodySize)+gap;

            tab.articleScroll = BeginPcPageScroll(view,tab.articleScroll,new Rect(0,0,width,Mathf.Max(view.height,height)),PcDomain.ArchiwumNaukiDoliny);
            bool returnClicked = canReturn && QuietButton(back,research.returnToArticle,Icon.NavigateBack,
                ResearchLink,Color32From(232,240,251),selected:true);
            Text(new Rect(x,titleY,columnWidth,titleHeight),author.name,Face.Sans,titleSize,Color.black,true);
            Text(new Rect(x,headingY,columnWidth,headingHeight),research.authorArticlesHeading,Face.Sans,headingSize,Color.black,true);
            foreach(var title in author.previousArticles)
                listY = ResearchBullet(x,listY,bulletWidth,columnWidth-bulletWidth,bodySize,gap,title);
            GUI.EndScrollView();
            if(returnClicked)PcHistory(-1);
        }

        float ResearchBullet(float x,float y,float bulletWidth,float width,int size,float gap,string body)
        {
            float height = Height(body,width,Face.Sans,size);
            Text(new Rect(x,y,bulletWidth,height),BrowserContent.bullet,Face.Sans,size,Color.black);
            Text(new Rect(x+bulletWidth,y,width,height),body,Face.Sans,size,Color.black);
            return y+height+gap;
        }

        (bool home,bool search,float height) PcResearchMasthead(Rect view,AYSResearchArchiveContent research,float scale)
        {
            var region = research.logoRegion;
            bool hasSymbol = research.logo && region.width>0 && region.height>0;
            float left = view.x+78*scale, symbolHeight = 71*scale;
            float symbolWidth = hasSymbol ? symbolHeight*(research.logo.width*region.width)/(research.logo.height*region.height) : 0;
            float nameX = hasSymbol ? left+symbolWidth+10*scale : left;
            float searchX = view.xMax-122*scale;
            int nameSize = Mathf.RoundToInt(45*scale);
            float naturalWidth = Style(Face.Sans,nameSize,Color.white,true,TextAnchor.MiddleLeft,false)
                .CalcSize(new GUIContent(research.brand)).x;
            float nameWidth = Mathf.Min(Mathf.Ceil(naturalWidth)+2,searchX-nameX-16*scale);
            float height = Mathf.Max(78*scale,Height(research.brand,nameWidth,Face.Sans,nameSize,true)+18*scale);
            var header = new Rect(view.x,view.y,view.width,height);
            Fill(header,Color.black);

            var search = new Rect(searchX,header.center.y-24*scale,48*scale,48*scale);
            var symbol = new Rect(left,header.center.y-symbolHeight*.5f,symbolWidth,symbolHeight);
            var name = new Rect(nameX,header.y,nameWidth,header.height);
            var home = Rect.MinMaxRect(left,header.y,name.xMax,header.yMax);
            float hover = PcHover(PcBrandHover,home,5f);
            var tint = Color.Lerp(Color.white,new Color(.74f,.85f,1),hover);
            if(hasSymbol && Event.current.type==EventType.Repaint)
            {
                var previous = GUI.color;
                GUI.color = tint;
                GUI.DrawTextureWithTexCoords(symbol,research.logo,region);
                GUI.color = previous;
            }
            Text(name,research.brand,Face.Sans,nameSize,tint,true,TextAnchor.MiddleLeft);

            float searchHover = PcHover(-2,search);
            var iconTint = Color.Lerp(Color.white,new Color(.74f,.85f,1),searchHover);
            if (research.searchIcon) DrawGlyphTexture(research.searchIcon,search,iconTint);
            else Glyph(Icon.Search,search,iconTint);
            return (Hit(home),Hit(search),height);
        }
    }
}
