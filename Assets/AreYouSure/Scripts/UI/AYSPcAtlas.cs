using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color AtlasBackground = Color32From(17, 24, 27);
        static readonly Color AtlasCard = Color32From(31, 41, 46);
        static readonly Color AtlasHover = Color32From(38, 53, 56);
        static readonly Color AtlasBorder = Color32From(51, 67, 72);
        static readonly Color AtlasAccent = Color32From(88, 209, 157);
        static readonly Color AtlasTitle = Color32From(237, 244, 241);
        static readonly Color AtlasText = Color32From(187, 206, 204);
        const float AtlasHeaderHeight = 54;

        void PcAtlas(Rect view)
        {
            var site = BrowserContent.atlas;
            Fill(view, AtlasBackground);
            if (!site) return;

            var tab = ActivePcTab;
            if (pcPage == PcPage.AtlasArticle && tab.article is { } article)
                PcAtlasArticle(view, site, article);
            else
                PcAtlasIndex(view, site);
        }

        void PcAtlasIndex(Rect view, AYSAtlasContent site)
        {
            const int columns = 3;
            const float gap = 16, inset = 16, titleTop = 29, previewGap = 7;
            const float gridTop = AtlasHeaderHeight + 15;
            float width = view.width - 17;
            float gridWidth = Mathf.Min(width - 48, 1220);
            float gridX = (width - gridWidth) * .5f;
            float cardWidth = (gridWidth - (columns - 1) * gap) / columns;
            float textWidth = cardWidth - 2 * inset;
            int titleSize = ReaderSize(22), previewSize = ReaderSize(15);
            float cardHeight = 151;
            foreach (var article in site.articles)
            {
                string preview = string.IsNullOrEmpty(article.preview) ? article.lead : article.preview;
                cardHeight = Mathf.Max(cardHeight, titleTop + Height(article.title, textWidth, Face.Serif, titleSize, true)
                    + previewGap + Height(preview, textWidth, Face.Sans, previewSize) + inset);
            }

            int rows = (site.articles.Length + columns - 1) / columns;
            float pageHeight = gridTop + rows * (cardHeight + gap) + 4;
            var tab = ActivePcTab;
            tab.atlasScroll = BeginPcPageScroll(view, tab.atlasScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)), PcDomain.AtlasNieba);
            PcAtlasMasthead(width, site.brand);

            AYSBrowserArticle opened = null;
            for (int i = 0; i < site.articles.Length; i++)
            {
                var article = site.articles[i];
                var card = new Rect(gridX + (i % columns) * (cardWidth + gap),
                    gridTop + (i / columns) * (cardHeight + gap), cardWidth, cardHeight);
                float hover = PcHover(i, card, 5f);
                var surface = new Rect(card.x, card.y - 5 * hover, card.width, card.height);
                if (hover > 0) Fill(new Rect(card.x + 2,card.y + 3,card.width,card.height),WithAlpha(Color.black,.4f*hover));
                Fill(surface, Color.Lerp(AtlasCard, AtlasHover, hover));
                Stroke(surface, Color.Lerp(AtlasBorder, AtlasAccent, hover));
                Fill(new Rect(surface.x + inset, surface.y + 13, 69 + 21 * hover, 4), AtlasAccent);
                float titleHeight = Height(article.title, textWidth, Face.Serif, titleSize, true);
                Text(new Rect(surface.x + inset, surface.y + titleTop, textWidth, titleHeight),
                    article.title, Face.Serif, titleSize, AtlasTitle, true);
                string preview = string.IsNullOrEmpty(article.preview) ? article.lead : article.preview;
                float previewY = surface.y + titleTop + titleHeight + previewGap;
                Text(new Rect(surface.x + inset, previewY, textWidth, surface.yMax - inset - previewY),
                    preview, Face.Sans, previewSize, AtlasText);
                if (Hit(card)) opened = article;
            }

            GUI.EndScrollView();
            if (opened != null) GoPc(PcPage.AtlasArticle, game.Channel, article:opened);
        }

        void PcAtlasArticle(Rect view, AYSAtlasContent site, AYSBrowserArticle article)
        {
            const float titleY = 88, gap = 20;
            float width = view.width - 17;
            float columnWidth = Mathf.Min(width - 64, 790);
            float x = (width - columnWidth) * .5f;
            int titleSize = ReaderSize(38), headingSize = ReaderSize(23), bodySize = ReaderSize(18);
            float titleHeight = Height(article.title, columnWidth, Face.Serif, titleSize, true);
            float leadY = titleY + titleHeight + gap;
            float leadHeight = Height(article.lead, columnWidth, Face.Sans, bodySize);
            float sectionsY = leadY + leadHeight + gap;
            float pageHeight = sectionsY + 10;
            foreach (var section in article.sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                    pageHeight += Height(section.heading, columnWidth, Face.Serif, headingSize, true);
                pageHeight += Height(section.body, columnWidth, Face.Sans, bodySize) + gap;
            }

            var tab = ActivePcTab;
            tab.articleScroll = BeginPcPageScroll(view, tab.articleScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)), PcDomain.AtlasNieba);
            bool openIndex = PcAtlasMasthead(width, site.brand, linkToIndex: true);
            Fill(new Rect(x, titleY - 16, 69, 4), AtlasAccent);
            Text(new Rect(x, titleY, columnWidth, titleHeight), article.title, Face.Serif, titleSize, AtlasTitle, true);
            Rule(x, leadY - 10, columnWidth, AtlasBorder);
            Text(new Rect(x, leadY, columnWidth, leadHeight), article.lead, Face.Sans, bodySize, AtlasTitle);
            float y = sectionsY;
            foreach (var section in article.sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                {
                    float headingHeight = Height(section.heading, columnWidth, Face.Serif, headingSize, true);
                    Text(new Rect(x, y, columnWidth, headingHeight), section.heading, Face.Serif, headingSize, AtlasTitle, true);
                    y += headingHeight;
                }
                float bodyHeight = Height(section.body, columnWidth, Face.Sans, bodySize);
                Text(new Rect(x, y, columnWidth, bodyHeight), section.body, Face.Sans, bodySize, AtlasText);
                y += bodyHeight + gap;
            }
            GUI.EndScrollView();
            if (openIndex) GoPc(PcPage.AtlasIndex, game.Channel);
        }

        bool PcAtlasMasthead(float width, string brand, bool linkToIndex = false)
        {
            Fill(new Rect(0, 0, width, AtlasHeaderHeight), AtlasCard);
            Rule(0, AtlasHeaderHeight - 1, width, AtlasBorder);
            var glyph = new Rect(24, 16, 22, 22);
            float titleWidth = Style(Face.Serif, 24, AtlasTitle, true, TextAnchor.MiddleLeft, false)
                .CalcSize(new GUIContent(brand)).x;
            var title = new Rect(glyph.xMax + 10, 0, titleWidth + 4, AtlasHeaderHeight);
            var link = Rect.MinMaxRect(glyph.x, 0, title.xMax, AtlasHeaderHeight);
            float hover = PcHover(PcBrandHover,link,4.4f);
            Glyph(Icon.Globe, glyph, AtlasAccent);
            Text(title, brand, Face.Serif, 24, Color.Lerp(AtlasTitle, AtlasAccent, hover), true, TextAnchor.MiddleLeft);
            if (hover > 0)
            {
                var bracketColor = WithAlpha(AtlasAccent,hover);
                float left = link.x - 6 - 4 * hover, right = link.xMax + 6 + 4 * hover;
                float height = 14 + 12 * hover, top = (AtlasHeaderHeight - height) * .5f;
                Fill(new Rect(left,top,2,height),bracketColor);
                Fill(new Rect(right-2,top,2,height),bracketColor);
                Fill(new Rect(left,top,6,2),bracketColor);
                Fill(new Rect(left,top+height-2,6,2),bracketColor);
                Fill(new Rect(right-6,top,6,2),bracketColor);
                Fill(new Rect(right-6,top+height-2,6,2),bracketColor);
            }
            return linkToIndex && Hit(link);
        }
    }
}
