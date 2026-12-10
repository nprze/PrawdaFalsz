using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color WikiPaper = new(.979f,.975f,.948f);
        static readonly Color WikiInk = new(.115f,.174f,.168f);
        static readonly Color WikiMuted = new(.278f,.357f,.34f);
        static readonly Color WikiTeal = new(.081f,.228f,.217f);
        static readonly Color WikiBorder = new(.735f,.797f,.776f);
        static readonly Color WikiVerifiedPaper = new(.867f,.935f,.882f);
        static readonly Color WikiVerifiedInk = new(.107f,.361f,.228f);
        static readonly Color WikiLink = new(.117f,.324f,.584f);
        static readonly Texture2D[] WikiGlobeFrames = new Texture2D[11];

        void PcWikiPage(Rect view)
        {
            var content = BrowserContent;
            var wiki = content.wiki;
            Fill(view,WikiPaper);

            const float sidebarWidth = 338, columnGap = 30, headingHeight = 38, sectionGap = 20, photoPadding = 8;
            float width = view.width-17;
            float contentWidth = Mathf.Min(width-64,1100);
            float x = (width-contentWidth)*.5f;
            float bodyWidth = contentWidth-sidebarWidth-columnGap;
            int bodySize = ReaderSize(16);
            int verificationTitleSize = ReaderSize(16), verificationDescriptionSize = ReaderSize(13);
            float noticeTextWidth = contentWidth-79;
            float verificationTitleHeight = Mathf.Max(28,Height(wiki.verificationTitle,noticeTextWidth,Face.System,verificationTitleSize,true));
            float verificationDescriptionHeight = Mathf.Max(24,Height(wiki.verificationDescription,noticeTextWidth,Face.System,verificationDescriptionSize));
            var notice = new Rect(x,140,contentWidth,23+verificationTitleHeight+verificationDescriptionHeight);
            float articleY = notice.yMax+23;
            float photoWidth = sidebarWidth-2*photoPadding;
            float photoAspect = wiki.illustration ? (float)wiki.illustration.height/wiki.illustration.width : 2f/3;
            float photoHeight = Mathf.Min(photoWidth,photoWidth*photoAspect);
            float figureX = x+bodyWidth+columnGap;
            var photo = new Rect(figureX+photoPadding,articleY+photoPadding,photoWidth,photoHeight);
            const float captionPadding = 12;
            int captionSize = ReaderSize(13), creditSize = ReaderSize(11);
            float captionWidth = sidebarWidth-2*captionPadding;
            var caption = new Rect(figureX+captionPadding,photo.yMax+9,captionWidth,
                Height(wiki.illustrationCaption,captionWidth,Face.System,captionSize,true));
            float creditHeight = string.IsNullOrEmpty(wiki.illustrationCredit) ? 0 :
                Height(wiki.illustrationCredit,captionWidth,Face.System,creditSize)+3;
            var credit = new Rect(caption.x,caption.yMax+3,captionWidth,creditHeight);
            var figure = new Rect(figureX,articleY,sidebarWidth,caption.yMax-articleY+creditHeight+11);
            float introHeight = Height(wiki.introduction,bodyWidth,Face.System,bodySize);
            float linkHeight = ReaderSize(16)+10;
            float contentHeight = articleY+introHeight+sectionGap;
            foreach(var section in wiki.sections)
                contentHeight += headingHeight+Height(section.body,bodyWidth,Face.System,bodySize)+sectionGap;
            contentHeight += 2*headingHeight+(wiki.references.Length+wiki.externalLinks.Length)*linkHeight+sectionGap+26;

            contentHeight = Mathf.Max(contentHeight,figure.yMax+sectionGap);

            var tab = ActivePcTab;
            tab.wikiScroll = BeginPcPageScroll(view,tab.wikiScroll,new Rect(0,0,width,Mathf.Max(view.height,contentHeight)), PcDomain.Pikiwedia);
            Fill(new Rect(0,0,width,58),WikiTeal);
            var logo = new Rect(x,12,34,34);
            float brandWidth = Style(Face.Serif,26,WikiPaper,true,TextAnchor.MiddleLeft,false)
                .CalcSize(new GUIContent(wiki.brand)).x;
            var wordmark = new Rect(logo.xMax+10,0,Mathf.Min(contentWidth-44,brandWidth+6),58);
            float hover = PcHover(PcBrandHover,Rect.MinMaxRect(logo.x,0,wordmark.xMax,58),3.7f);
            Shape(logo,Color.Lerp(WikiVerifiedPaper,Color.white,hover),9);
            PcWikiGlobe(new Rect(logo.x+6,logo.y+6,22,22),hover);
            Text(wordmark,wiki.brand,Face.Serif,26,WikiPaper,true,TextAnchor.MiddleLeft);

            Text(new Rect(x,75,contentWidth,48),wiki.articleTitle,Face.Serif,35,WikiInk,true);
            Rule(x,126,contentWidth,WikiBorder);
            Shape(notice,WikiVerifiedPaper,5);
            Fill(new Rect(notice.x,notice.y,5,notice.height),WikiVerifiedInk);
            var check = new Rect(notice.x+18,notice.center.y-16,32,32);
            Shape(check,WikiVerifiedInk,16);
            Glyph(Icon.Check,new Rect(check.x+7,check.y+7,18,18),WikiPaper);
            Text(new Rect(notice.x+64,notice.y+12,noticeTextWidth,verificationTitleHeight),
                wiki.verificationTitle,Face.System,verificationTitleSize,WikiVerifiedInk,true);
            Text(new Rect(notice.x+64,notice.y+13+verificationTitleHeight,noticeTextWidth,verificationDescriptionHeight),
                wiki.verificationDescription,Face.System,verificationDescriptionSize,WikiMuted);

            Fill(figure,Color.white);
            Stroke(figure,WikiBorder);
            if(wiki.illustration)GUI.DrawTexture(photo,wiki.illustration,ScaleMode.ScaleToFit);
            Text(caption,wiki.illustrationCaption,Face.System,captionSize,WikiInk,true);
            Text(credit,wiki.illustrationCredit,Face.System,creditSize,WikiMuted);

            Text(new Rect(x,articleY,bodyWidth,introHeight),wiki.introduction,Face.System,bodySize,WikiInk);
            float y = articleY+introHeight+sectionGap;
            foreach(var section in wiki.sections)
            {
                PcWikiHeading(x,y,bodyWidth,section.heading);
                y += headingHeight;
                float height = Height(section.body,bodyWidth,Face.System,bodySize);
                Text(new Rect(x,y,bodyWidth,height),section.body,Face.System,bodySize,WikiInk);
                y += height+sectionGap;
            }

            PcWikiHeading(x,y,bodyWidth,wiki.referencesHeading);
            y += headingHeight;
            for(int i=0;i<wiki.references.Length;i++)
            {
                PcWikiReference(new Rect(x,y,bodyWidth,linkHeight),$"{i+1}{wiki.referenceNumberSuffix}",
                    wiki.references[i],wiki.linkSuffix,bodySize);
                y += linkHeight;
            }
            y += sectionGap;
            PcWikiHeading(x,y,bodyWidth,wiki.externalLinksHeading);
            y += headingHeight;
            foreach(var link in wiki.externalLinks)
            {
                PcWikiReference(new Rect(x,y,bodyWidth,linkHeight),content.bullet,link,wiki.linkSuffix,bodySize);
                y += linkHeight;
            }
            GUI.EndScrollView();
        }

        static void PcWikiGlobe(Rect icon,float hover)
        {
            if (Event.current.type != EventType.Repaint) return;
            int frame = Mathf.RoundToInt(hover*WikiGlobeFrames.Length);
            if (frame == 0)
            {
                Glyph(Icon.Globe,icon,WikiTeal);
                return;
            }

            var texture = WikiGlobeFrames[frame-1];
            if (!texture) texture = WikiGlobeFrames[frame-1] = MakeGlyph(Icon.Globe,35f*frame/WikiGlobeFrames.Length);
            DrawGlyphTexture(texture,icon,WikiTeal);
        }

        void PcWikiReference(Rect row,string marker,AYSWikiReference reference,string suffix,int bodySize)
        {
            Text(new Rect(row.x,row.y,24,row.height),marker,Face.System,bodySize,WikiMuted,false,TextAnchor.MiddleLeft);
            string title = reference.title+suffix;
            float titleWidth = Style(Face.System,bodySize,WikiLink,false,TextAnchor.MiddleLeft,false)
                .CalcSize(new GUIContent(title)).x;
            var label = new Rect(row.x+25,row.y,Mathf.Min(row.width-25,Mathf.Ceil(titleWidth)),row.height);
            Text(label,title,Face.System,bodySize,WikiLink,false,TextAnchor.MiddleLeft);
            Text(new Rect(label.xMax+9,row.y,row.xMax-label.xMax-9,row.height),
                reference.source,Face.System,ReaderSize(13),WikiMuted,false,TextAnchor.MiddleLeft);
        }

        void PcWikiHeading(float x,float y,float width,string heading)
        {
            Text(new Rect(x,y,width,32),heading,Face.Serif,23,WikiInk,true);
            Rule(x,y+30,width,WikiBorder);
        }
    }
}
