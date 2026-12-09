using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color KronikaPaper = new(.987f,.982f,.965f);
        static readonly Color KronikaInk = new(.115f,.102f,.094f);
        static readonly Color KronikaMuted = new(.362f,.317f,.269f);
        static readonly Color KronikaAccent = new(.624f,.301f,.086f);
        static readonly Color KronikaMark = new(.961f,.755f,.314f);
        static readonly Color KronikaRule = new(.825f,.787f,.717f);

        void PcNewsPage(Rect view)
        {
            var content = BrowserContent;
            var article = content.news;
            Fill(view,KronikaPaper);
            if(!article)return;

            const float headerHeight = 61, categoryY = 84, sectionGap = 25;
            float width = view.width-17;
            float articleWidth = Mathf.Min(width-64,1000);
            float x = (width-articleWidth)*.5f;
            float bodyWidth = Mathf.Min(articleWidth,790);
            int titleSize = ReaderSize(42), leadSize = ReaderSize(21), headingSize = ReaderSize(23), bodySize = ReaderSize(17);
            float categoryHeight = Mathf.Max(22,Height(article.category,articleWidth,Face.System,14,true));
            float titleY = categoryY+categoryHeight+6;
            float titleHeight = Height(article.title,articleWidth,Face.System,titleSize,true);
            float metadataY = titleY+titleHeight+10;
            string metadata = $"{article.author}   {content.bylineSeparator}   {article.publicationDate}";
            float metadataHeight = Height(metadata,articleWidth-14,Face.System,ReaderSize(14));
            float leadY = metadataY+metadataHeight+26;
            float leadHeight = Height(article.lead,articleWidth,Face.System,leadSize,true);
            var image = new Rect(x,leadY+leadHeight+18,articleWidth,articleWidth*.50f);
            float captionHeight = Height(article.illustrationCaption,articleWidth,Face.System,ReaderSize(13));
            float bodyY = article.illustration?image.yMax+captionHeight+29:leadY+leadHeight+sectionGap;
            float pageHeight = bodyY+12;
            foreach(var section in article.sections)
                pageHeight += Height(section.heading,bodyWidth,Face.System,headingSize,true)
                    +Height(section.body,bodyWidth,Face.System,bodySize)+sectionGap;

            var tab = ActivePcTab;
            tab.newsScroll = GUI.BeginScrollView(view,tab.newsScroll,new Rect(0,0,width,Mathf.Max(view.height,pageHeight)));
            Fill(new Rect(0,0,width,headerHeight),Color.white);
            Rule(0,headerHeight,width,KronikaRule);
            var mark = new Rect(x,13,35,35);
            Shape(mark,KronikaMark,7);
            Glyph(Icon.Feed,new Rect(mark.x+7,mark.y+7,21,21),KronikaInk);
            Text(new Rect(mark.xMax+10,0,articleWidth-45,headerHeight),article.brand,Face.System,26,KronikaInk,true,TextAnchor.MiddleLeft);

            Text(new Rect(x,categoryY,articleWidth,categoryHeight),article.category,Face.System,14,KronikaAccent,true);
            Text(new Rect(x,titleY,articleWidth,titleHeight),article.title,Face.System,titleSize,KronikaInk,true);
            Fill(new Rect(x,metadataY,3,metadataHeight),KronikaMark);
            Text(new Rect(x+12,metadataY,articleWidth-14,metadataHeight),metadata,Face.System,ReaderSize(14),KronikaMuted);
            Rule(x,metadataY+metadataHeight+13,articleWidth,KronikaRule);
            Text(new Rect(x,leadY,articleWidth,leadHeight),article.lead,Face.System,leadSize,KronikaInk,true);

            if(article.illustration)
            {
                GUI.DrawTexture(image,article.illustration,ScaleMode.ScaleAndCrop);
                Text(new Rect(x,image.yMax+7,articleWidth,captionHeight),article.illustrationCaption,
                    Face.System,ReaderSize(13),KronikaMuted);
            }

            float y = bodyY;
            foreach(var section in article.sections)
            {
                float headingHeight = Height(section.heading,bodyWidth,Face.System,headingSize,true);
                float bodyHeight = Height(section.body,bodyWidth,Face.System,bodySize);
                Text(new Rect(x,y,bodyWidth,headingHeight),section.heading,Face.System,headingSize,KronikaInk,true);
                y += headingHeight;
                Text(new Rect(x,y,bodyWidth,bodyHeight),section.body,Face.System,bodySize,KronikaInk);
                y += bodyHeight+sectionGap;
            }
            GUI.EndScrollView();
        }
    }
}
