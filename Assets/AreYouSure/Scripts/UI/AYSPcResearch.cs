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

        void PcResearchPage(Rect view)
        {
            var research = BrowserContent.research;
            float scale = Mathf.Clamp(view.width / 1920f, .5f, .85f);
            float headerHeight = 78 * scale;
            Fill(view,ResearchPaper);
            var masthead = PcResearchMasthead(new Rect(view.x,view.y,view.width,headerHeight),research,scale);
            var body = Rect.MinMaxRect(view.x,view.y+headerHeight,view.xMax,view.yMax);
            var tab = ActivePcTab;

            if (pcPage == PcPage.WeatherReport)
            {
                PcWeatherReport(body,research,scale);
                if (masthead.home || masthead.search)
                {
                    if (masthead.home) ResetResearchSearch(tab);
                    tab.researchScroll = Vector2.zero;
                    tab.focusResearchQuery = masthead.search;
                    GoPc(PcPage.ResearchArchive,game.Channel);
                }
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
            float contentWidth = width-x-138*scale, rowsY = 382*scale;
            float rowHeight = 59*scale;
            int rowSize = ReaderSize(Mathf.RoundToInt(33*scale));
            string query = tab.researchFilter;
            bool showAll = string.IsNullOrEmpty(query) || string.Equals(query,research.defaultQuery,StringComparison.OrdinalIgnoreCase);
            bool showFallback = research.results.Length == 0 && research.fallbackReport;
            int matchCount = showFallback ? 1 : 0;
            foreach (var result in research.results)
                if (ResearchResultMatches(result,query,showAll)) matchCount++;

            float height = rowsY+rowHeight*Mathf.Max(matchCount,1)+95*scale;
            tab.researchScroll = BeginPcPageScroll(view,tab.researchScroll,
                new Rect(0,0,width,Mathf.Max(view.height,height)), PcDomain.ArchiwumNaukiDoliny);
            Text(new Rect(x,115*scale,contentWidth,70*scale),research.resultsHeading,Face.Sans,
                ReaderSize(Mathf.RoundToInt(50*scale)),Color.black,true);

            var form = new Rect(x,237*scale,contentWidth,81*scale);
            bool search = ResearchSearchForm(form,research,tab,scale);
            float y = rowsY, textX = x+54*scale;
            AYSBrowserArticle opened = null;
            if (showFallback && ResearchResultRow(0,textX,y,contentWidth,rowHeight,rowSize,scale,
                research.fallbackReport.title,null,true))
                opened = research.fallbackReport;

            for (int i=0;i<research.results.Length;i++)
            {
                var result = research.results[i];
                if (!ResearchResultMatches(result,query,showAll)) continue;
                if (ResearchResultRow(i,textX,y,contentWidth,rowHeight,rowSize,scale,result.label,result.qualifier,result.article))
                    opened = result.article;
                y += rowHeight;
            }
            if (matchCount == 0)
                Text(new Rect(textX,y,contentWidth,rowHeight),research.noResults,Face.Sans,rowSize,Color.black);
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
            int size = ReaderSize(Mathf.RoundToInt(38*scale));
            float border = 4*scale;
            var input = new Rect(queryField.x+31*scale,form.y+border,queryField.width-55*scale,form.height-2*border);
            var categoryLabel = new Rect(category.x+35*scale,form.y,category.width-116*scale,form.height);
            float hover = PcHover(-3,button);
            Fill(button,Color.Lerp(ResearchPaper,new Color(.90f,.93f,.97f),hover));
            Stroke(form,ResearchBorder,border);
            Fill(new Rect(queryField.xMax,form.y,border,form.height),ResearchBorder);
            Stroke(button,Color.black,border);
            Text(categoryLabel,research.categoryLabel,Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft);
            var arrow = new Rect(category.xMax-87*scale,category.center.y-15.5f*scale,58*scale,31*scale);
            if (research.categoryIcon) DrawGlyphTexture(research.categoryIcon,arrow,Color.white);

            tab.researchQuery ??= research.defaultQuery ?? string.Empty;
            bool submit = Event.current.type == EventType.KeyDown && GUI.GetNameOfFocusedControl() == ResearchQueryControl &&
                Event.current.keyCode is KeyCode.Return or KeyCode.KeypadEnter;
            if (submit) Event.current.Use();
            GUI.SetNextControlName(ResearchQueryControl);
            tab.researchQuery = GUI.TextField(input,tab.researchQuery,Style(Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft,false));
            if (tab.focusResearchQuery && Event.current.type == EventType.Repaint)
            {
                GUI.FocusControl(ResearchQueryControl);
                tab.focusResearchQuery = false;
            }
            Text(button,research.searchButton,Face.Sans,size,Color.black,true,TextAnchor.MiddleCenter);
            return Hit(button) || submit;
        }

        bool ResearchResultRow(int index,float x,float y,float width,float height,int size,float scale,
            string label,string qualifier,bool isLink)
        {
            float bulletWidth = 31*scale;
            Text(new Rect(x,y,bulletWidth,height),BrowserContent.bullet,Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft);
            x += bulletWidth;
            width -= 85*scale;
            float labelWidth = Mathf.Min(width,Style(Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft,false)
                .CalcSize(new GUIContent(label)).x);
            var link = new Rect(x,y,labelWidth,height);
            float hover = isLink ? PcHover(index,link,7f) : 0;
            var color = isLink ? ResearchLink : Color.black;
            Text(link,label,Face.Sans,size,color,false,TextAnchor.MiddleLeft);
            Fill(new Rect(link.x,link.center.y+size*.6f,link.width*hover,scale*2),ResearchLink);
            if (!string.IsNullOrEmpty(qualifier))
                Text(new Rect(link.xMax+10*scale,y,width-labelWidth-10*scale,height),qualifier,
                    Face.Sans,size,Color.black,false,TextAnchor.MiddleLeft);
            return isLink && Hit(link);
        }

        void PcWeatherReport(Rect view,AYSResearchArchiveContent research,float scale)
        {
            var tab = ActivePcTab;
            var publication = tab.article ? tab.article : research.fallbackReport;
            if (!publication) return;

            float width = view.width-17, x = 108*scale, titleY = 59*scale;
            float titleWidth = Mathf.Min(width-2*x,1200*scale);
            float bodyX = x+44*scale, bulletWidth = 31*scale;
            float bodyWidth = width-bodyX-bulletWidth-140*scale;
            int titleSize = ReaderSize(Mathf.RoundToInt(56*scale));
            int dateSize = ReaderSize(Mathf.RoundToInt(38*scale));
            int bodySize = ReaderSize(Mathf.RoundToInt(29*scale));
            float titleHeight = Height(publication.title,titleWidth,Face.Sans,titleSize,true);
            float dateY = titleY+titleHeight+35*scale;
            string date = tab.article ? Array.Find(research.results,result=>result.article==publication)?.date : research.reportMetadata;
            float dateHeight = string.IsNullOrEmpty(date) ? 0 : Height(date,width-2*x,Face.Sans,dateSize);
            float authorHeight = tab.article || string.IsNullOrEmpty(research.reportAuthor) ? 0 : 44*scale;
            float bodyY = dateY+dateHeight+authorHeight+32*scale;
            float gap = 5*scale;
            float height = bodyY+70*scale;
            if (!string.IsNullOrEmpty(publication.lead))
                height += Height(publication.lead,bodyWidth,Face.Sans,bodySize)+gap;
            foreach (var section in publication.sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                    height += Height(section.heading,bodyWidth,Face.Sans,bodySize,true)+gap;
                if (!string.IsNullOrEmpty(section.body))
                    height += Height(section.body,bodyWidth,Face.Sans,bodySize)+gap;
            }

            var scroll = BeginPcPageScroll(view,tab.articleScroll,new Rect(0,0,width,Mathf.Max(view.height,height)), PcDomain.ArchiwumNaukiDoliny);
            tab.articleScroll = scroll;
            Text(new Rect(x,titleY,titleWidth,titleHeight),publication.title,Face.Sans,titleSize,Color.black,true);
            if (authorHeight > 0)
                Text(new Rect(x,dateY,width-2*x,authorHeight),research.reportAuthor,Face.Sans,bodySize,Color.black,true);
            if (dateHeight > 0)
                Text(new Rect(x,dateY+authorHeight,width-2*x,dateHeight),date,Face.Sans,dateSize,Color.black);

            float y = bodyY;
            if (!string.IsNullOrEmpty(publication.lead))
                y = ResearchBullet(bodyX,y,bulletWidth,bodyWidth,bodySize,gap,publication.lead);
            foreach (var section in publication.sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                {
                    float headingHeight = Height(section.heading,bodyWidth,Face.Sans,bodySize,true);
                    Text(new Rect(bodyX+bulletWidth,y,bodyWidth,headingHeight),section.heading,Face.Sans,bodySize,Color.black,true);
                    y += headingHeight+gap;
                }
                if (!string.IsNullOrEmpty(section.body))
                    y = ResearchBullet(bodyX,y,bulletWidth,bodyWidth,bodySize,gap,section.body);
            }
            GUI.EndScrollView();
        }

        float ResearchBullet(float x,float y,float bulletWidth,float width,int size,float gap,string body)
        {
            float height = Height(body,width,Face.Sans,size);
            Text(new Rect(x,y,bulletWidth,height),BrowserContent.bullet,Face.Sans,size,Color.black);
            Text(new Rect(x+bulletWidth,y,width,height),body,Face.Sans,size,Color.black);
            return y+height+gap;
        }

        (bool home,bool search) PcResearchMasthead(Rect view,AYSResearchArchiveContent research,float scale)
        {
            Fill(view,Color.black);
            var logo = new Rect(view.x+78*scale,view.center.y-35.5f*scale,521*scale,71*scale);
            var home = new Rect(logo.x,view.y,405*scale,view.height);
            float hover = PcHover(PcBrandHover,home,5f);
            var tint = Color.Lerp(Color.white,new Color(.74f,.85f,1),hover);
            if (research.logo) DrawGlyphTexture(research.logo,logo,tint);
            else Text(home,research.brand,Face.Sans,Mathf.RoundToInt(45*scale),tint,true,TextAnchor.MiddleLeft);

            var search = new Rect(view.xMax-122*scale,view.center.y-24*scale,48*scale,48*scale);
            float searchHover = PcHover(-2,search);
            var iconTint = Color.Lerp(Color.white,new Color(.74f,.85f,1),searchHover);
            if (research.searchIcon) DrawGlyphTexture(research.searchIcon,search,iconTint);
            else Glyph(Icon.Search,search,iconTint);
            return (Hit(home),Hit(search));
        }
    }
}
