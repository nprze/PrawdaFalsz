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
            if (site.homeSections.Length > 0)
            {
                PcOnatHomepage(view, site);
                return;
            }

            var tab = ActivePcTab;
            float width = view.width - 17;
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float columnWidth = Mathf.Min(930, width - 72);
            float x = (width - columnWidth) * .5f;
            float top = NewsHeaderHeight * scale + 18, y = top;
            int titleSize = 28, leadSize = 16;
            foreach (var article in site.articles)
                y += Height(article.title, columnWidth - 60, Face.Sans, titleSize, true)
                    + Height(article.lead, columnWidth - 60, Face.Sans, leadSize) + 35;

            tab.newsIndexScroll = BeginPcPageScroll(view, tab.newsIndexScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, y + 16)), PcDomain.Onat);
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
            if (TakeOnatNavClick()) return;
            if (opened != null) GoPc(PcPage.NewsArticle, game.Channel, article:opened);
        }

        void PcOnatHomepage(Rect view, AYSKronikaContent site)
        {
            const float designWidth = 1920, minimumSectionHeight = 950, sectionBottomMargin = 48;
            const float featuredTitleWidth = 650, featuredTitleOffset = 370, featuredBottomPadding = 28;
            const float teaserWidth = 330, teaserTitleOffset = 164, teaserGap = 16;
            float width = view.width - 17;
            float scale = Mathf.Min(width / designWidth, 1);
            float left = (width - designWidth * scale) * .5f;
            float mastheadHeight = NewsHeaderHeight * Mathf.Min(width / NewsDesignWidth, 1);
            int featuredFontSize = Mathf.RoundToInt(51 * scale);
            int teaserFontSize = Mathf.RoundToInt(38 * scale);
            var heights = new (float featured, float upper, float lower, float section)[site.homeSections.Length];

            float totalHeight = mastheadHeight + sectionBottomMargin * scale;
            for (int i = 0; i < heights.Length; i++)
            {
                var section = site.homeSections[i];
                float rowY = i % 2 == 1 ? 276 : 240;
                float teasersY = i % 2 == 1 ? rowY : rowY + 37;
                float featured = Mathf.Max(616, featuredTitleOffset + featuredBottomPadding
                    + Height(OnatHeadline(section.featured), featuredTitleWidth * scale, Face.Sans, featuredFontSize, true) / scale);
                float upper = Mathf.Max(259, teaserTitleOffset
                    + Height(OnatHeadline(section.upperTeaser), teaserWidth * scale, Face.Sans, teaserFontSize) / scale);
                float lower = Mathf.Max(298, teaserTitleOffset
                    + Height(OnatHeadline(section.lowerTeaser), teaserWidth * scale, Face.Sans, teaserFontSize) / scale);
                float bottom = Mathf.Max(rowY + featured, teasersY + upper + teaserGap + lower);
                float sectionHeight = Mathf.Max(minimumSectionHeight, bottom + sectionBottomMargin);
                heights[i] = (featured, upper, lower, sectionHeight);
                totalHeight += sectionHeight * scale;
            }

            var tab = ActivePcTab;
            tab.newsIndexScroll = BeginPcPageScroll(view, tab.newsIndexScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, totalHeight)), PcDomain.Onat);
            PcNewsMasthead(width, site);

            AYSBrowserArticle opened = null;
            float top = mastheadHeight;
            for (int i = 0; i < site.homeSections.Length; i++)
            {
                var section = site.homeSections[i];
                var (featuredHeight, upperHeight, lowerHeight, sectionHeight) = heights[i];
                Rect At(float x, float y, float w, float h) => new(left + x * scale, top + y * scale, w * scale, h * scale);
                bool mirror = i % 2 == 1;
                float featuredX = mirror ? 1101 : 108;
                float teaserX = mirror ? 659 : 899;
                float rowY = mirror ? 276 : 240;

                DrawNewsTexture(At(108, 44, 1644, 112), section.banner);
                OnatPromotionBadge(At(mirror ? 1317 : 61, mirror ? 24 : 116, 495, 80),
                    site.homePromotionFrame, site.homePromotionText, scale);
                DrawNewsTexture(mirror ? At(96, rowY, 507, 639) : At(1339, rowY, 474, 598), section.sidePromotion);
                OnatPromotionBadge(mirror ? At(46, rowY + 28, 495, 80) : At(1375, rowY + 493, 520, 84),
                    site.homePromotionFrame, section.sidePromotionText, scale);

                var featured = OnatHomeCard(i * 3, section.featured, At(featuredX, rowY, 712, featuredHeight),
                    At(featuredX + 18, rowY + 42, 676, 299),
                    At(featuredX + 31, rowY + featuredTitleOffset, featuredTitleWidth, featuredHeight - featuredTitleOffset - featuredBottomPadding),
                    site.homeCardBackground, featuredFontSize, scale);

                float teasersY = rowY + (mirror ? 0 : 37);
                float lowerY = teasersY + upperHeight + teaserGap;
                var upper = OnatHomeCard(i * 3 + 1, section.upperTeaser, At(teaserX, teasersY, teaserWidth, upperHeight),
                    At(teaserX, teasersY, teaserWidth, 154),
                    At(teaserX, teasersY + teaserTitleOffset, teaserWidth, upperHeight - teaserTitleOffset), null, teaserFontSize, scale);
                var lower = OnatHomeCard(i * 3 + 2, section.lowerTeaser, At(teaserX, lowerY, teaserWidth, lowerHeight),
                    At(teaserX, lowerY, teaserWidth, 154),
                    At(teaserX, lowerY + teaserTitleOffset, teaserWidth, lowerHeight - teaserTitleOffset), null, teaserFontSize, scale);
                opened = featured ?? upper ?? lower ?? opened;
                top += sectionHeight * scale;
            }

            GUI.EndScrollView();
            if (TakeOnatNavClick()) return;
            if (opened) GoPc(PcPage.NewsArticle, game.Channel, article:opened);
        }

        static string OnatHeadline(AYSOnatHomeCard card) =>
            string.IsNullOrWhiteSpace(card?.headline) ? card?.article?.Title : card.headline;

        void OnatPromotionBadge(Rect rect, Texture2D frame, string caption, float scale)
        {
            DrawNewsTexture(rect, frame);
            Text(rect, caption, Face.Sans, Mathf.RoundToInt(44 * scale), Color.black, true, TextAnchor.MiddleCenter);
        }

        AYSBrowserArticle OnatHomeCard(int hoverId, AYSOnatHomeCard card, Rect area, Rect picture, Rect caption,
            Texture2D background, int fontSize, float scale)
        {
            if (card == null) return null;
            float hover = card.article ? PcHover(hoverId, area, 8f) : 0;
            DrawNewsTexture(area, background);
            if (hover > 0)
                Shape(area, WithAlpha(background ? Color.white : KronikaMasthead, hover * .08f), 18 * scale);
            if (card.image)
            {
                GUI.DrawTexture(picture, card.image, ScaleMode.ScaleAndCrop);
                if (hover > 0) Stroke(picture, WithAlpha(KronikaMasthead, hover), Mathf.Max(1, 2 * scale));
            }

            Color color = background ? Color.white : Color.Lerp(Color.black, KronikaMasthead, hover);
            Text(caption, OnatHeadline(card), Face.Sans, fontSize, color, background);
            return card.article && Hit(area) ? card.article : null;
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
            var design = System.Array.Find(article.articleDesigns, item => item != null && item.article == publication);
            var topAd = design?.topAd ? design.topAd : article.topAd;
            var sideAd = design == null ? article.sideAd : design.sideAd;
            var illustration = design == null ? article.illustration : design.illustration;
            var secondIllustration = design?.secondIllustration;
            // The fallback article can show two archive maps with their colour scales instead of a picture.
            var mapArchive = design == null ? article.illustrationArchive : null;
            var firstMap = mapArchive ? mapArchive.MapFor(article.illustrationFirstYear, article.illustrationFirstMonth) : null;
            var secondMap = mapArchive ? mapArchive.MapFor(article.illustrationSecondYear, article.illustrationSecondMonth) : null;
            bool showMaps = firstMap && secondMap;
            if (showMaps) { illustration = null; secondIllustration = null; }
            bool showPair = illustration && secondIllustration;
            if (!illustration) illustration = secondIllustration;
            string sideAdText = design == null ? article.sideAdText : design.sideAdText;
            string illustrationCaption = design == null ? article.illustrationCaption : null;
            bool showByline = publication == article.fallbackArticle || design != null;
            string title = publication.title, lead = publication.lead;
            var sections = publication.sections;
            const float mainX = 92, mainWidth = 800, titleWidth = 936;
            const float sidebarX = 977, sidebarWidth = 294, illustrationGap = 50, blockGap = 22;
            float width = view.width - 17;
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float left = (width - NewsDesignWidth * scale) * .5f;

            Rect At(float x, float y, float w, float h) => new(left + x * scale, y * scale, w * scale, h * scale);
            int Size(float points) => Mathf.Max(1, Mathf.RoundToInt(points * scale));

            int titleSize = Size(51), bodySize = Size(19);
            float titleY = topAd ? 193 : 86;
            float categoryHeight = selected != null || string.IsNullOrEmpty(article.category) ? 0 :
                Height(article.category, mainWidth * scale, Face.Sans, bodySize, true) / scale + 4;
            float titleHeight = Height(title, titleWidth * scale, Face.Sans, titleSize, true) / scale;
            float bylineY = titleY + categoryHeight + titleHeight + 8;
            float leadY = bylineY + (showByline ? 86 : 10);
            float textWidth = mainWidth * scale;
            float leadHeight = Height(lead, textWidth, Face.Sans, bodySize) / scale;
            float illustrationWidth = showPair ? 290 : 390;
            float illustrationY = leadY + leadHeight + 5;
            float illustrationHeight = illustration ? illustrationWidth * illustration.height / illustration.width : 0;
            float secondHeight = showPair ? illustrationWidth * secondIllustration.height / secondIllustration.width : 0;
            float illustrationBottom = illustrationY + Mathf.Max(illustrationHeight, secondHeight);
            float captionHeight = illustration && !string.IsNullOrEmpty(illustrationCaption)
                ? Height(illustrationCaption, textWidth, Face.Sans, Size(13)) / scale + 7 : 0;
            float bodyStart = illustration ? illustrationBottom + captionHeight + 6 : leadY + leadHeight + blockGap;
            const float mapWidth = 380, mapGap = 40;
            float mapHeight = mapWidth * 9f / 16f, mapTop = leadY + leadHeight + 8, mapLabel = 26;
            float mapLegendHeight = showMaps ? Mathf.Max(
                TemperatureLegend(firstMap, new Rect(0, 0, mapWidth * scale, 0), Size(12), 12 * scale, false),
                TemperatureLegend(secondMap, new Rect(0, 0, mapWidth * scale, 0), Size(12), 12 * scale, false)) / scale : 0;
            if (showMaps) bodyStart = mapTop + mapLabel + mapHeight + 8 + mapLegendHeight + blockGap;
            float bodyEnd = bodyStart;
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                    bodyEnd += Height(section.heading, textWidth, Face.Sans, bodySize, true) / scale;
                bodyEnd += Height(section.body, textWidth, Face.Sans, bodySize) / scale + blockGap;
            }

            float sidebarY = bylineY + 8;
            float sideAdHeight = sideAd ? sidebarWidth * sideAd.height / sideAd.width : 0;
            float sidebarEnd = sideAd ? sidebarY + sideAdHeight + 17 : 0;
            float pageHeight = (Mathf.Max(bodyEnd, sidebarEnd) + 35) * scale;
            var scroll = BeginPcPageScroll(view, selected == null ? tab.newsScroll : tab.articleScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)), PcDomain.Onat);
            if (selected == null) tab.newsScroll = scroll;
            else tab.articleScroll = scroll;
            bool openIndex = PcNewsMasthead(width, article, article.articles.Length > 0);

            if (topAd)
            {
                DrawNewsTexture(At(77, 87, 1169, 80), topAd);
                DrawNewsTexture(At(928, 76, 402, 65), article.topAdFrame);
                Text(At(932, 76, 394, 65), article.topAdText, Face.System, Size(24), KronikaAdRed, true, TextAnchor.MiddleCenter);
            }

            Text(At(mainX, titleY, mainWidth, categoryHeight), article.category, Face.Sans, bodySize, Color.black, true);
            Text(At(mainX, titleY + categoryHeight, titleWidth, titleHeight), title, Face.Sans, titleSize, Color.black, true);
            if (showByline)
            {
                DrawNewsTexture(At(mainX, bylineY, 275, 33), article.authorBackground);
                float authorX = article.authorBackground ? mainX + 48 : mainX;
                bool hasBadge = design != null && design.authorBadge;
                Text(At(authorX, bylineY, mainX + (hasBadge ? 231 : 268) - authorX, 33), design?.author ?? article.author,
                    Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleLeft);
                if (hasBadge) DrawNewsTexture(At(mainX + 234, bylineY + 6, 20, 20), design.authorBadge);
                Text(At(mainX, bylineY + 49, 290, 19), design?.publicationDate ?? article.publicationDate, Face.Sans, Size(13), Color.black);
                float metricsX = mainX + 298, metricsY = bylineY - 5;
                DrawNewsTexture(At(metricsX, metricsY, 222, 42), article.metricsBackground);
                Text(At(metricsX + 51, metricsY, 47, 42), design?.viewCount ?? article.viewCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
                Text(At(metricsX + 168, metricsY, 47, 42), design?.likeCount ?? article.likeCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
            }
            Text(At(mainX, leadY, mainWidth, leadHeight), lead, Face.Sans, bodySize, Color.black);
            if (illustration)
            {
                DrawNewsTexture(At(mainX, illustrationY, illustrationWidth, illustrationHeight), illustration);
                if (showPair)
                    DrawNewsTexture(At(mainX + illustrationWidth + illustrationGap, illustrationY, illustrationWidth, secondHeight),
                        secondIllustration);
                if (captionHeight > 0)
                    Text(At(mainX, illustrationBottom + 7, mainWidth, captionHeight - 7), illustrationCaption, Face.Sans, Size(13), Color.black);
            }
            if (showMaps)
            {
                for (int side = 0; side < 2; side++)
                {
                    var map = side == 0 ? firstMap : secondMap;
                    int year = side == 0 ? article.illustrationFirstYear : article.illustrationSecondYear;
                    int month = Mathf.Clamp(side == 0 ? article.illustrationFirstMonth : article.illustrationSecondMonth, 1, 12);
                    float mapX = mainX + side * (mapWidth + mapGap);
                    Text(At(mapX, mapTop, mapWidth, mapLabel), $"Mapa Onatu: {ArchiveMonths[month - 1].ToLowerInvariant()} {year}",
                        Face.Sans, Size(15), Color.black, true, TextAnchor.MiddleLeft);
                    var frame = At(mapX, mapTop + mapLabel, mapWidth, mapHeight);
                    DrawTemperatureMap(map, frame);
                    TemperatureLegend(map, new Rect(frame.x, frame.yMax + 8 * scale, frame.width, 0), Size(12), 12 * scale, true);
                }
            }

            float y = bodyStart;
            foreach (var section in sections)
            {
                if (!string.IsNullOrEmpty(section.heading))
                {
                    float headingHeight = Height(section.heading, textWidth, Face.Sans, bodySize, true) / scale;
                    Text(At(mainX, y, mainWidth, headingHeight), section.heading, Face.Sans, bodySize, Color.black, true);
                    y += headingHeight;
                }
                float bodyHeight = Height(section.body, textWidth, Face.Sans, bodySize) / scale;
                Text(At(mainX, y, mainWidth, bodyHeight), section.body, Face.Sans, bodySize, Color.black);
                y += bodyHeight + blockGap;
            }

            if (sideAd)
            {
                DrawNewsTexture(At(sidebarX, sidebarY, sidebarWidth, sideAdHeight), sideAd);
                float badgeX = sidebarX + sidebarWidth - 130, badgeY = sidebarY + sideAdHeight - 65;
                DrawNewsTexture(At(badgeX, badgeY, 192, 82), article.sideAdFrame);
                Text(At(badgeX + 5, badgeY + 1, 182, 77), sideAdText, Face.Serif, Size(31), KronikaAdRed, true, TextAnchor.MiddleCenter);
            }
            GUI.EndScrollView();
            if (TakeOnatNavClick()) return;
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
            // "Pogoda" and "Archiwum" links next to the logo; the page acts on them after its scroll view ends (TakeOnatNavClick).
            OnatNavLink(At(284, 1, 104, 29), "Pogoda", OnatWeatherHover, PcPage.NewsWeather, pcPage == PcPage.NewsWeather, Size(18));
            OnatNavLink(At(396, 1, 118, 29), "Archiwum", OnatArchiveHover, PcPage.NewsArchive,
                pcPage is PcPage.NewsArchive or PcPage.NewsArchiveEntry, Size(18));
            DrawNewsTexture(At(757, 8, 465, 43), site.taglineFrame);
            Text(At(765, 8, 449, 43), site.tagline, Face.Serif, Size(24), KronikaYellow, false, TextAnchor.MiddleCenter);
            DrawNewsTexture(At(1247, 12, 34, 34), site.searchIcon);
            DrawNewsTexture(At(1303, 13, 31, 35), site.profileIcon);
            return linkToIndex && Hit(link);
        }

        void OnatNavLink(Rect area, string label, int hoverId, PcPage target, bool current, int fontSize)
        {
            float lit = Mathf.Max(PcHover(hoverId, area, 6.8f), current ? 1 : 0);
            if (lit > 0) Fill(area, WithAlpha(Color.black, .14f * lit));
            Text(area, label, Face.Sans, fontSize, Color.Lerp(Color.white, KronikaYellow, lit), true, TextAnchor.MiddleCenter);
            if (Hit(area)) onatNavClick = target;
        }

        static void DrawNewsTexture(Rect rect, Texture2D texture)
        {
            if (texture) GUI.DrawTexture(rect, texture);
        }
    }
}
