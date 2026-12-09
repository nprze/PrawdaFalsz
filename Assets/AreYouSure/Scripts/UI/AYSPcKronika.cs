using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color KronikaMasthead = Color32From(193, 69, 25);
        static readonly Color KronikaYellow = Color32From(245, 220, 0);
        static readonly Color KronikaAdRed = Color32From(231, 61, 43);
        static readonly Color KronikaImageBorder = Color32From(190, 195, 197);
        const float NewsDesignWidth = 1366, NewsHeaderHeight = 55;

        void PcNewsIndex(Rect view)
        {
            var site = BrowserContent.news;
            Fill(view, Color.white);
            if (!site) return;

            var tab = ActivePcTab;
            float width = view.width - 17;
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float columnWidth = Mathf.Min(930, width - 72);
            float x = (width - columnWidth) * .5f;
            float top = NewsHeaderHeight * scale + 18, y = top;
            int titleSize = ReaderSize(28), leadSize = ReaderSize(16);
            foreach (var article in site.articles)
                y += Height(article.title, columnWidth - 60, Face.Sans, titleSize, true)
                    + Height(article.lead, columnWidth - 60, Face.Sans, leadSize) + 35;

            tab.newsIndexScroll = GUI.BeginScrollView(view, tab.newsIndexScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, y + 16)));
            PcNewsMasthead(width, site);
            AYSBrowserArticle opened = null;
            y = top;
            for (int i = 0; i < site.articles.Length; i++)
            {
                var article = site.articles[i];
                float textWidth = columnWidth - 60;
                float titleHeight = Height(article.title, textWidth, Face.Sans, titleSize, true);
                float leadHeight = Height(article.lead, textWidth, Face.Sans, leadSize);
                var row = new Rect(x, y, columnWidth, titleHeight + leadHeight + 35);
                float hover = PcHover(i, row, 8f);
                Fill(row, WithAlpha(Color32From(252, 244, 239), hover));
                Text(new Rect(x + 12, y + 11, textWidth, titleHeight), article.title, Face.Sans, titleSize,
                    Color.Lerp(Color.black, KronikaMasthead, hover), true);
                Text(new Rect(x + 12, y + 15 + titleHeight, textWidth, leadHeight),
                    article.lead, Face.Sans, leadSize, Ink);
                Glyph(Icon.Forward, new Rect(row.xMax - 31 + 4 * hover, y + 19, 17, 17), KronikaMasthead);
                Rule(row.x, row.yMax - 1, row.width, KronikaImageBorder);
                if (Hit(row)) opened = article;
                y = row.yMax;
            }
            GUI.EndScrollView();
            if (opened != null) GoPc(PcPage.NewsArticle, game.Channel, article:opened);
        }

        void PcNewsPage(Rect view)
        {
            var article = BrowserContent.news;
            Fill(view, Color.white);
            if (!article) return;

            var tab = ActivePcTab;
            var selected = tab.article;
            var publication = selected ? selected : article.fallbackArticle;
            if (!publication) return;
            string title = publication.title, lead = publication.lead;
            var sections = publication.sections;
            const float mainX = 86, mainRight = 946, rightImageX = 1007, rightImageWidth = 303;
            const float textX = 98, blockGap = 22;
            float width = view.width - 17;
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float left = (width - NewsDesignWidth * scale) * .5f;

            Rect At(float x, float y, float w, float h) => new(left + x * scale, y * scale, w * scale, h * scale);
            int Size(float points) => Mathf.Max(1, Mathf.RoundToInt(points * scale));

            int titleSize = ReaderSize(Size(51)), bodySize = ReaderSize(Size(19));
            float titleY = article.topAd ? 193 : 86;
            float categoryHeight = selected != null || string.IsNullOrEmpty(article.category) ? 0 :
                Height(article.category, (mainRight - mainX) * scale, Face.Sans, bodySize, true) / scale + 4;
            float titleHeight = Height(title, (mainRight - 92) * scale, Face.Sans, titleSize, true) / scale;
            float bylineY = titleY + categoryHeight + titleHeight + 10;
            float leadY = bylineY + (selected == null ? 78 : 10);
            float textWidth = (mainRight - textX) * scale;
            float leadHeight = Height(lead, textWidth, Face.Sans, bodySize) / scale;
            float bodyStart = leadY + leadHeight + blockGap;
            float bodyEnd = bodyStart;
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                    bodyEnd += Height(section.heading, textWidth, Face.Sans, bodySize, true) / scale;
                bodyEnd += Height(section.body, textWidth, Face.Sans, bodySize) / scale + blockGap;
            }

            float sidebarY = titleY + 49;
            float imageY = sidebarY + (article.sideAd ? 222 : 0);
            float imageHeight = article.illustration ? rightImageWidth * article.illustration.height / article.illustration.width : 0;
            float captionHeight = article.illustration && !string.IsNullOrEmpty(article.illustrationCaption)
                ? Height(article.illustrationCaption, rightImageWidth * scale, Face.Sans, Size(13)) / scale + 7 : 0;
            float sidebarEnd = imageY + imageHeight + captionHeight;
            float pageHeight = (Mathf.Max(bodyEnd, sidebarEnd) + 35) * scale;
            var scroll = GUI.BeginScrollView(view, selected == null ? tab.newsScroll : tab.articleScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)));
            if (selected == null) tab.newsScroll = scroll;
            else tab.articleScroll = scroll;
            bool openIndex = PcNewsMasthead(width, article, article.articles.Length > 0);

            if (article.topAd)
            {
                DrawNewsTexture(At(77, 87, 1169, 80), article.topAd);
                DrawNewsTexture(At(928, 76, 402, 65), article.topAdFrame);
                Text(At(932, 76, 394, 65), article.topAdText, Face.System, Size(24), KronikaAdRed, true, TextAnchor.MiddleCenter);
            }

            Text(At(mainX, titleY, mainRight - mainX, categoryHeight), article.category, Face.Sans, bodySize, Color.black, true);
            Text(At(92, titleY + categoryHeight, mainRight - 92, titleHeight), title, Face.Sans, titleSize, Color.black, true);
            if (selected == null)
            {
                DrawNewsTexture(At(mainX, bylineY, 275, 33), article.authorBackground);
                float authorX = article.authorBackground ? 134 : mainX;
                Text(At(authorX, bylineY, 355 - authorX, 33), article.author, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleLeft);
                Text(At(mainX, bylineY + 46, 290, 19), article.publicationDate, Face.Sans, Size(13), Color.black);
                DrawNewsTexture(At(719, bylineY + 9, 227, 43), article.metricsBackground);
                Text(At(771, bylineY + 9, 47, 43), article.viewCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
                Text(At(890, bylineY + 9, 47, 43), article.likeCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
            }
            Text(At(textX, leadY, mainRight - textX, leadHeight), lead, Face.Sans, bodySize, Color.black);

            float y = bodyStart;
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                {
                    float headingHeight = Height(section.heading, textWidth, Face.Sans, bodySize, true) / scale;
                    Text(At(textX, y, mainRight - textX, headingHeight), section.heading, Face.Sans, bodySize, Color.black, true);
                    y += headingHeight;
                }
                float bodyHeight = Height(section.body, textWidth, Face.Sans, bodySize) / scale;
                Text(At(textX, y, mainRight - textX, bodyHeight), section.body, Face.Sans, bodySize, Color.black);
                y += bodyHeight + blockGap;
            }

            if (article.sideAd)
            {
                DrawNewsTexture(At(997, sidebarY, 310, 172), article.sideAd);
                DrawNewsTexture(At(1152, sidebarY + 116, 173, 75), article.sideAdFrame);
                Text(At(1157, sidebarY + 117, 163, 70), article.sideAdText, Face.Serif, Size(26), KronikaAdRed, true, TextAnchor.MiddleCenter);
            }
            if (article.illustration)
            {
                var image = At(rightImageX, imageY, rightImageWidth, imageHeight);
                DrawNewsTexture(image, article.illustration);
                Stroke(image, KronikaImageBorder, 2 * scale);
                Text(At(rightImageX, imageY + imageHeight + 7, rightImageWidth, captionHeight),
                    article.illustrationCaption, Face.Sans, Size(13), Color.black);
            }
            GUI.EndScrollView();
            if (openIndex)
            {
                tab.newsIndexScroll = Vector2.zero;
                GoPc(PcPage.NewsIndex, game.Channel);
            }
        }

        bool PcNewsMasthead(float width, AYSKronikaContent site, bool linkToIndex = false)
        {
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float left = (width - NewsDesignWidth * scale) * .5f;
            Rect At(float x, float y, float w, float h) => new(left + x * scale, y * scale, w * scale, h * scale);
            int Size(float points) => Mathf.Max(1, Mathf.RoundToInt(points * scale));

            var link = At(53, 0, 144, NewsHeaderHeight);
            float hover = PcHover(PcBrandHover, link, 6.8f);
            Fill(new Rect(0, 0, width, NewsHeaderHeight * scale), KronikaMasthead);
            if (site.logo) DrawNewsTexture(At(57 + 3 * hover, -11 - 2 * hover, 211 + 13 * hover, 86 + 5.3f * hover), site.logo);
            else Text(At(57 + 3 * hover, -2 * hover, 209, NewsHeaderHeight), site.brand, Face.Serif, Size(33 + 2 * hover),
                Color.Lerp(KronikaYellow, Color.white, .4f * hover), false, TextAnchor.MiddleLeft);
            Fill(At(58, 49, 124 * hover, 2), WithAlpha(KronikaYellow, hover));
            Fill(At(274, 31, 449, 2), KronikaYellow);
            DrawNewsTexture(At(757, 8, 465, 43), site.taglineFrame);
            Text(At(765, 8, 449, 43), site.tagline, Face.Serif, Size(24), KronikaYellow, false, TextAnchor.MiddleCenter);
            DrawNewsTexture(At(1247, 12, 34, 34), site.searchIcon);
            DrawNewsTexture(At(1303, 13, 31, 35), site.profileIcon);
            return linkToIndex && Hit(link);
        }

        static void DrawNewsTexture(Rect rect, Texture2D texture)
        {
            if (texture) GUI.DrawTexture(rect, texture);
        }
    }
}
