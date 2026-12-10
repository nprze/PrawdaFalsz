using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color WikiPaper = Color32From(254,254,254);
        static readonly Color WikiInk = Color32From(24,27,29);
        static readonly Color WikiMuted = Color32From(71,78,83);
        static readonly Color WikiHeader = Color32From(232,234,236);
        static readonly Color WikiBorder = Color32From(155,162,165);
        static readonly Color WikiVerifiedPaper = new(.867f,.935f,.882f);
        static readonly Color WikiVerifiedInk = new(.107f,.361f,.228f);
        static readonly Color WikiLink = Color32From(22,76,151);
        static readonly Texture2D[] WikiGlobeFrames = new Texture2D[11];

        void PcWikiPage(Rect view)
        {
            var content = BrowserContent;
            var tab = ActivePcTab;
            var wiki = content.WikiArticleFor(tab.result);
            Fill(view,WikiPaper);
            if(!wiki)return;

            const float headerHeight = 49, columnGap = 31, sectionGap = 18, headingHeight = 34, figurePadding = 7;
            float width = view.width-17;
            float contentWidth = Mathf.Min(width-72,1100);
            float x = (width-contentWidth)*.5f;
            float sidebarWidth = contentWidth*.365f;
            float figureX = x+contentWidth-sidebarWidth;
            float bodyWidth = wiki.illustration || wiki.additionalIllustration
                ? contentWidth-columnGap-sidebarWidth : contentWidth;
            int bodySize = 16, sectionSize = 19, captionSize = 13;
            float titleY = headerHeight+23;
            float titleHeight = Height(wiki.Title,contentWidth,Face.System,34,true);
            bool showAuthor = !string.IsNullOrEmpty(wiki.author);
            float titleBottom = titleY+titleHeight;
            var author = new Rect(x+contentWidth-214,titleBottom+10,214,25);
            float articleY = (showAuthor ? author.yMax : titleBottom)+18;

            float introHeadingHeight = string.IsNullOrEmpty(wiki.introductionHeading) ? 0
                : Height(wiki.introductionHeading,bodyWidth,Face.System,sectionSize,true)+4;
            float introHeight = Height(wiki.introduction,bodyWidth,Face.System,bodySize);
            float sectionsY = articleY+introHeadingHeight+introHeight+sectionGap;
            float endOfBody = sectionsY;
            float secondFigureY = sectionsY;
            int secondFigureSection = Mathf.Clamp(wiki.additionalIllustrationSection-1,0,Mathf.Max(0,wiki.sections.Length-1));
            for(int i=0;i<wiki.sections.Length;i++)
            {
                if(i==secondFigureSection)secondFigureY = endOfBody;
                var section = wiki.sections[i];
                endOfBody += WikiSectionHeadingHeight(section.heading,bodyWidth,sectionSize)
                    +Height(section.body,bodyWidth,Face.System,bodySize)+sectionGap;
            }

            var figure = new Rect(figureX,articleY,sidebarWidth,WikiFigureHeight(wiki.illustration,
                sidebarWidth,figurePadding,wiki.illustrationCaption,wiki.illustrationCredit,captionSize));
            if(figure.height>0)secondFigureY = Mathf.Max(secondFigureY,figure.yMax+sectionGap);
            var secondFigure = new Rect(figureX,secondFigureY,sidebarWidth,WikiFigureHeight(wiki.additionalIllustration,
                sidebarWidth,figurePadding,wiki.additionalIllustrationCaption,null,captionSize));
            if(figure.height>0)endOfBody = Mathf.Max(endOfBody,figure.yMax+sectionGap);
            if(secondFigure.height>0)endOfBody = Mathf.Max(endOfBody,secondFigure.yMax+sectionGap);

            // Two temperature maps one under the other, under the article text.
            // Both maps come from the archive, so they show the same data and scales as the Onat archive.
            var archive = wiki.comparisonArchive;
            var firstMap = archive ? archive.MapFor(wiki.comparisonFirstYear,wiki.comparisonFirstMonth) : null;
            var secondMap = archive ? archive.MapFor(wiki.comparisonSecondYear,wiki.comparisonSecondMonth) : null;
            bool comparison = firstMap && secondMap;
            float comparisonMapWidth = Mathf.Min(contentWidth-16,760), comparisonMapHeight = comparisonMapWidth*9f/16f;
            int comparisonLabelSize = 15, comparisonLegendSize = 12;
            const float comparisonSwatch = 13, comparisonGap = 22;
            float LegendHeightOf(AYSTemperatureMap map) =>
                TemperatureLegend(map,new Rect(0,0,comparisonMapWidth,0),comparisonLegendSize,comparisonSwatch,false);
            float ComparisonBlock(AYSTemperatureMap map) => comparisonLabelSize+10+comparisonMapHeight+8+LegendHeightOf(map);
            float comparisonCaptionHeight = comparison && !string.IsNullOrEmpty(wiki.comparisonCaption)
                ? Height(wiki.comparisonCaption,comparisonMapWidth,Face.System,captionSize,true)+6 : 0;
            var comparisonBox = new Rect(x,endOfBody,contentWidth,comparison
                ? 8+ComparisonBlock(firstMap)+comparisonGap+ComparisonBlock(secondMap)+comparisonCaptionHeight+10 : 0);
            if(comparison)endOfBody = comparisonBox.yMax+sectionGap;
            bool verified = !string.IsNullOrEmpty(wiki.verificationTitle);
            int noticeTitleSize = 16, noticeDescriptionSize = 13;
            float noticeWidth = contentWidth-75;
            float noticeTitleHeight = verified ? Height(wiki.verificationTitle,noticeWidth,Face.System,noticeTitleSize,true) : 0;
            float noticeDescriptionHeight = verified && !string.IsNullOrEmpty(wiki.verificationDescription)
                ? Height(wiki.verificationDescription,noticeWidth,Face.System,noticeDescriptionSize) : 0;
            var notice = new Rect(x,endOfBody,contentWidth,Mathf.Max(49,noticeTitleHeight+noticeDescriptionHeight+23));
            float referencesY = verified ? notice.yMax+sectionGap : endOfBody;

            bool showReferences = !string.IsNullOrEmpty(wiki.referencesHeading);
            bool showLinks = !string.IsNullOrEmpty(wiki.externalLinksHeading);
            float referenceBodyHeight = showReferences
                ? headingHeight+WikiReferenceListHeight(wiki.references,contentWidth,bodySize,null) : 0;
            float noteHeight = !string.IsNullOrEmpty(wiki.referencesNote)
                ? Height(wiki.referencesNote,contentWidth,Face.System,14)+10 : 0;
            float linksY = referencesY+referenceBodyHeight+noteHeight+sectionGap;
            float end = showLinks ? linksY+headingHeight+WikiReferenceListHeight(wiki.externalLinks,contentWidth,bodySize,wiki.linkSuffix)
                : referencesY+referenceBodyHeight+noteHeight;

            tab.articleScroll = BeginPcPageScroll(view,tab.articleScroll,new Rect(0,0,width,Mathf.Max(view.height,end+28)),PcDomain.Pikiwedia);
            DrawWikiHeader(content,wiki,new Rect(0,0,width,headerHeight),x);
            Text(new Rect(x,titleY,contentWidth,titleHeight),wiki.Title,Face.System,34,WikiInk,true);
            if(showAuthor)
            {
                if(content.wikiAuthorPlate)GUI.DrawTexture(author,content.wikiAuthorPlate,ScaleMode.StretchToFill);
                else
                {
                    Shape(author,WikiHeader,12);
                    Glyph(Icon.Person,new Rect(author.x+11,author.y+5,15,15),WikiInk);
                }
                Text(new Rect(author.x+36,author.y,author.width-45,author.height),wiki.author,Face.System,14,WikiInk,false,TextAnchor.MiddleLeft);
            }

            if(verified)
            {
                Shape(notice,WikiVerifiedPaper,5);
                Fill(new Rect(notice.x,notice.y,5,notice.height),WikiVerifiedInk);
                var check = new Rect(notice.x+18,notice.center.y-16,32,32);
                Shape(check,WikiVerifiedInk,16);
                Glyph(Icon.Check,new Rect(check.x+7,check.y+7,18,18),WikiPaper);
                Text(new Rect(notice.x+63,notice.y+11,noticeWidth,noticeTitleHeight),
                    wiki.verificationTitle,Face.System,noticeTitleSize,WikiVerifiedInk,true);
                Text(new Rect(notice.x+63,notice.y+11+noticeTitleHeight,noticeWidth,noticeDescriptionHeight),
                    wiki.verificationDescription,Face.System,noticeDescriptionSize,WikiMuted);
            }

            DrawWikiFigure(figure,wiki.illustration,figurePadding,wiki.illustrationCaption,wiki.illustrationCredit,captionSize);
            DrawWikiFigure(secondFigure,wiki.additionalIllustration,figurePadding,wiki.additionalIllustrationCaption,null,captionSize);
            if(comparison)
            {
                Fill(comparisonBox,Color.white);
                Stroke(comparisonBox,WikiBorder);
                float mapLeft = comparisonBox.center.x-comparisonMapWidth*.5f, top = comparisonBox.y+8;
                for(int side=0;side<2;side++)
                {
                    var map = side==0 ? firstMap : secondMap;
                    int year = side==0 ? wiki.comparisonFirstYear : wiki.comparisonSecondYear;
                    int month = Mathf.Clamp(side==0 ? wiki.comparisonFirstMonth : wiki.comparisonSecondMonth,1,12);
                    string label = $"Archiwum Onatu: {ArchiveMonths[month-1].ToLowerInvariant()} {year}";
                    Text(new Rect(mapLeft,top,comparisonMapWidth,comparisonLabelSize+6),label,Face.System,comparisonLabelSize,WikiInk,true);
                    var mapRect = new Rect(mapLeft,top+comparisonLabelSize+10,comparisonMapWidth,comparisonMapHeight);
                    DrawTemperatureMap(map,mapRect);
                    TemperatureLegend(map,new Rect(mapLeft,mapRect.yMax+8,comparisonMapWidth,0),comparisonLegendSize,comparisonSwatch,true);
                    top += ComparisonBlock(map)+comparisonGap;
                }
                Text(new Rect(mapLeft,comparisonBox.yMax-comparisonCaptionHeight-6,comparisonMapWidth,comparisonCaptionHeight),
                    wiki.comparisonCaption,Face.System,captionSize,WikiInk,true);
            }
            Text(new Rect(x,articleY,bodyWidth,introHeadingHeight),wiki.introductionHeading,Face.System,sectionSize,WikiLink,true);
            Text(new Rect(x,articleY+introHeadingHeight,bodyWidth,introHeight),wiki.introduction,Face.System,bodySize,WikiInk);
            float y = sectionsY;
            foreach(var section in wiki.sections)
            {
                float heading = WikiSectionHeadingHeight(section.heading,bodyWidth,sectionSize);
                Text(new Rect(x,y,bodyWidth,heading),section.heading,Face.System,sectionSize,WikiInk,true);
                y += heading;
                float height = Height(section.body,bodyWidth,Face.System,bodySize);
                Text(new Rect(x,y,bodyWidth,height),section.body,Face.System,bodySize,WikiInk);
                y += height+sectionGap;
            }

            if(showReferences)
            {
                PcWikiHeading(x,referencesY,contentWidth,wiki.referencesHeading);
                y = referencesY+headingHeight;
                for(int i=0;i<wiki.references.Length;i++)
                {
                    string marker = $"{wiki.referenceNumberPrefix}{i+1}{wiki.referenceNumberSuffix}";
                    y += PcWikiReference(x,y,contentWidth,marker,wiki.references[i],null,bodySize);
                }
            }
            Text(new Rect(x,referencesY+referenceBodyHeight+4,contentWidth,noteHeight),
                wiki.referencesNote,Face.System,14,WikiMuted,true);

            if(showLinks)
            {
                PcWikiHeading(x,linksY,contentWidth,wiki.externalLinksHeading);
                y = linksY+headingHeight;
                foreach(var link in wiki.externalLinks)
                    y += PcWikiReference(x,y,contentWidth,content.bullet,link,wiki.linkSuffix,bodySize);
            }
            GUI.EndScrollView();
        }

        void DrawWikiHeader(AYSBrowserContent content,AYSPikiwediaContent wiki,Rect header,float x)
        {
            Fill(header,WikiHeader);
            Rule(0,header.yMax,header.width,WikiBorder);
            var logo = new Rect(x,10,151,29);
            float hover = PcHover(PcBrandHover,logo,3.7f);
            if(content.wikiLogo)
            {
                logo.x += 3*hover;
                GUI.DrawTexture(logo,content.wikiLogo,ScaleMode.ScaleToFit);
            }
            else
            {
                PcWikiGlobe(new Rect(x,12,25,25),hover);
                Text(new Rect(x+34,0,132,header.height),wiki.brand,Face.Serif,25,WikiInk,true,TextAnchor.MiddleLeft);
            }
        }

        float WikiSectionHeadingHeight(string title,float width,int size) =>
            string.IsNullOrEmpty(title) ? 0 : Height(title,width,Face.System,size,true)+5;

        static float WikiImageHeight(Texture2D image,float width) => Mathf.Min(width,width*image.height/image.width);

        float WikiFigureHeight(Texture2D image,float width,float padding,string caption,string credit,int captionSize)
        {
            if(!image)return 0;
            float innerWidth = width-2*padding;
            return 2*padding+WikiImageHeight(image,innerWidth)
                +(string.IsNullOrEmpty(caption)?0:Height(caption,innerWidth,Face.System,captionSize,true)+5)
                +(string.IsNullOrEmpty(credit)?0:Height(credit,innerWidth,Face.System,11)+5);
        }

        void DrawWikiFigure(Rect figure,Texture2D image,float padding,string caption,string credit,int captionSize)
        {
            if(!image)return;
            Fill(figure,Color.white);
            Stroke(figure,WikiBorder);
            float width = figure.width-2*padding;
            var picture = new Rect(figure.x+padding,figure.y+padding,width,WikiImageHeight(image,width));
            GUI.DrawTexture(picture,image,ScaleMode.ScaleToFit);
            float y = picture.yMax;
            if(!string.IsNullOrEmpty(caption))
            {
                float height = Height(caption,width,Face.System,captionSize,true);
                Text(new Rect(picture.x,y+5,width,height),caption,Face.System,captionSize,WikiInk,true);
                y += height+5;
            }
            if(!string.IsNullOrEmpty(credit))
                Text(new Rect(picture.x,y+5,width,figure.yMax-y-padding-5),credit,Face.System,11,WikiMuted);
        }

        static void PcWikiGlobe(Rect icon,float hover)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int frame = Mathf.RoundToInt(hover*WikiGlobeFrames.Length);
            if(frame==0)
            {
                Glyph(Icon.Globe,icon,WikiInk);
                return;
            }

            var texture = WikiGlobeFrames[frame-1];
            if(!texture)texture = WikiGlobeFrames[frame-1] = MakeGlyph(Icon.Globe,35f*frame/WikiGlobeFrames.Length);
            DrawGlyphTexture(texture,icon,WikiInk);
        }

        float WikiReferenceListHeight(AYSWikiReference[] references,float width,int bodySize,string suffix)
        {
            float height = 0;
            foreach(var reference in references)height += WikiReferenceHeight(reference,width,bodySize,suffix);
            return height;
        }

        float WikiReferenceHeight(AYSWikiReference reference,float width,int bodySize,string suffix) =>
            Height(reference.title+suffix,width-31,Face.System,bodySize,true)
            +(string.IsNullOrEmpty(reference.source)?0:Height(reference.source,width-31,Face.System,13))+3;

        float PcWikiReference(float x,float y,float width,string marker,AYSWikiReference reference,string suffix,int bodySize)
        {
            string title = reference.title+suffix;
            float titleHeight = Height(title,width-31,Face.System,bodySize,true);
            Text(new Rect(x,y,31,titleHeight),marker,Face.System,bodySize,WikiLink,true);
            Text(new Rect(x+31,y,width-31,titleHeight),title,Face.System,bodySize,WikiLink,true);
            float height = WikiReferenceHeight(reference,width,bodySize,suffix);
            Text(new Rect(x+31,y+titleHeight,width-31,height-titleHeight),reference.source,Face.System,13,WikiMuted);
            return height;
        }

        void PcWikiHeading(float x,float y,float width,string heading)
        {
            Text(new Rect(x,y,width,28),heading,Face.System,21,WikiInk,true);
            Rule(x,y+27,width,WikiBorder);
        }
    }
}
