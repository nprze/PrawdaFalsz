using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color ResearchPaper = new(.976f,.966f,.934f);
        static readonly Color ResearchMasthead = new(.195f,.15f,.23f);
        static readonly Color ResearchPanel = new(.923f,.907f,.947f);
        static readonly Color ResearchRule = new(.772f,.741f,.809f);
        static readonly Color ResearchInk = new(.132f,.108f,.17f);
        static readonly Color ResearchEntry = new(.222f,.312f,.456f);
        static readonly Color ResearchLink = new(.096f,.247f,.57f);

        void PcResearchPage(Rect view)
        {
            var content = BrowserContent;
            var research = content.research;
            Fill(view,ResearchPaper);
            if(pcPage==PcPage.WeatherReport)
            {
                PcWeatherReport(view,research);
                return;
            }

            const float gutter = 32, sectionGap = 20;
            float width = view.width-17;
            float textWidth = Mathf.Min(width-2*gutter,1030);
            int entrySize = ReaderSize(15);
            float introHeight = Height(research.introduction,Mathf.Min(textWidth,790),Face.System,entrySize);
            float sectionTop = 76+introHeight+24;
            float reportHeight = ResearchRowHeight(research.reportTitle,textWidth,entrySize,true);
            float contentHeight = sectionTop+12+38+reportHeight+sectionGap;
            foreach(string entry in research.weatherEntries)
                contentHeight += ResearchRowHeight(entry,textWidth,entrySize);
            foreach(var section in research.catalogSections)
            {
                contentHeight += 38+sectionGap;
                foreach(string entry in section.entries)
                    contentHeight += ResearchRowHeight(entry,textWidth,entrySize);
            }

            var tab = ActivePcTab;
            tab.researchScroll = GUI.BeginScrollView(view,tab.researchScroll,
                new Rect(0,0,width,Mathf.Max(view.height,contentHeight)));
            bool scrollToTop = PcResearchMasthead(new Rect(0,0,width,56),research.brand);
            Text(new Rect(gutter,76,Mathf.Min(textWidth,790),introHeight),research.introduction,Face.System,entrySize,ResearchInk);
            float y = ResearchSectionHeading(gutter,sectionTop,textWidth,research.weatherHeading);
            Text(new Rect(gutter+4,y+2,16,23),content.bullet,Face.System,entrySize,ResearchEntry);
            var label = new Rect(gutter+22,y+2,textWidth-42,reportHeight-2);
            float titleWidth = Style(Face.System,entrySize,ResearchLink,true).CalcSize(new GUIContent(research.reportTitle)).x;
            var link = new Rect(label.x-3,y,Mathf.Min(label.width,titleWidth+28),reportHeight-2);
            if(link.Contains(Event.current.mousePosition))Shape(link,ResearchPanel,4);
            Text(label,research.reportTitle,Face.System,entrySize,ResearchLink,true);
            Glyph(Icon.Forward,new Rect(link.xMax-16,y+5,13,13),ResearchLink);
            bool openReport = Hit(link);
            y = ResearchRows(gutter,y+reportHeight,textWidth,entrySize,research.weatherEntries,content.bullet)+sectionGap;

            foreach(var section in research.catalogSections)
            {
                y = ResearchSectionHeading(gutter,y,textWidth,section.heading);
                y = ResearchRows(gutter,y,textWidth,entrySize,section.entries,content.bullet)+sectionGap;
            }
            GUI.EndScrollView();
            if(scrollToTop)tab.researchScroll = Vector2.zero;
            if(openReport)
            {
                tab.reportScroll = Vector2.zero;
                GoPc(PcPage.WeatherReport,game.Channel);
            }
        }

        void PcWeatherReport(Rect view,AYSResearchArchiveContent research)
        {
            const float titleTop = 107, sectionGap = 24;
            float width = view.width-17;
            float articleWidth = Mathf.Min(width-64,790);
            float x = (width-articleWidth)*.5f;
            int titleSize = ReaderSize(34), headingSize = ReaderSize(21), bodySize = ReaderSize(17);
            float titleHeight = Height(research.reportTitle,articleWidth,Face.Serif,titleSize,true);
            float headingHeight = headingSize+12;
            float metadataY = titleTop+titleHeight+10;
            float sectionsY = metadataY+81;
            float contentHeight = sectionsY+10;
            foreach(var section in research.reportSections)
                contentHeight += headingHeight+Height(section.body,articleWidth,Face.Serif,bodySize)+sectionGap;

            var tab = ActivePcTab;
            tab.reportScroll = GUI.BeginScrollView(view,tab.reportScroll,
                new Rect(0,0,width,Mathf.Max(view.height,contentHeight)));
            bool openArchive = PcResearchMasthead(new Rect(0,0,width,56),research.brand);
            Text(new Rect(x,78,articleWidth,24),research.weatherHeading,Face.System,14,ResearchEntry,true);
            Text(new Rect(x,titleTop,articleWidth,titleHeight),research.reportTitle,Face.Serif,titleSize,ResearchInk,true);
            Text(new Rect(x,metadataY,articleWidth,22),research.reportAuthor,
                Face.System,15,ResearchInk,true);
            Text(new Rect(x,metadataY+25,articleWidth,22),research.reportMetadata,
                Face.System,14,ResearchEntry);
            Rule(x,metadataY+58,articleWidth,ResearchRule);

            float y = sectionsY;
            foreach(var section in research.reportSections)
            {
                float bodyHeight = Height(section.body,articleWidth,Face.Serif,bodySize);
                Text(new Rect(x,y,articleWidth,headingHeight),section.heading,Face.Serif,headingSize,ResearchInk,true);
                y += headingHeight;
                Text(new Rect(x,y,articleWidth,bodyHeight),section.body,Face.Serif,bodySize,ResearchInk);
                y += bodyHeight+sectionGap;
            }
            GUI.EndScrollView();
            if(openArchive)
            {
                tab.researchScroll = Vector2.zero;
                GoPc(PcPage.ResearchArchive,game.Channel);
            }
        }

        float ResearchRowHeight(string text,float width,int size,bool emphasized=false) =>
            Mathf.Max(25,Height(text,width-42,Face.System,size,emphasized)+4);

        float ResearchSectionHeading(float x,float y,float width,string heading)
        {
            Text(new Rect(x,y,width,33),heading,Face.Serif,24,ResearchInk,true);
            Rule(x,y+32,width,ResearchRule);
            return y+38;
        }

        float ResearchRows(float x,float y,float width,int size,string[] entries,string bullet)
        {
            foreach(string entry in entries)
            {
                float height = ResearchRowHeight(entry,width,size);
                Text(new Rect(x+4,y+2,16,23),bullet,Face.System,size,ResearchEntry);
                Text(new Rect(x+22,y+2,width-42,height-2),entry,Face.System,size,ResearchEntry);
                y += height;
            }
            return y;
        }

        bool PcResearchMasthead(Rect view,string title)
        {
            Fill(new Rect(view.x,view.y,view.width,56),ResearchMasthead);
            var icon = new Rect(view.x+30,view.y+13,30,30);
            Shape(icon,new Color(.36f,.28f,.42f),6);
            Glyph(Icon.Archive,new Rect(icon.x+6,icon.y+6,18,18),Cream);
            float titleWidth = Style(Face.Serif,24,ResearchPaper,true,TextAnchor.MiddleLeft,false)
                .CalcSize(new GUIContent(title)).x;
            var link = new Rect(icon.xMax+11,view.y+13,Mathf.Min(view.width-90,Mathf.Ceil(titleWidth)),30);
            bool hovered = link.Contains(Event.current.mousePosition);
            Text(new Rect(link.x,view.y,view.width-90,56),title,Face.Serif,24,hovered?ResearchRule:ResearchPaper,true,TextAnchor.MiddleLeft);
            return Hit(link);
        }
    }
}
