using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color KronikaMasthead = Color32From(193, 69, 25);
        static readonly Color KronikaYellow = Color32From(245, 220, 0);
        static readonly Color KronikaAdRed = Color32From(231, 61, 43);
        static readonly Color KronikaImageBorder = Color32From(190, 195, 197);

        void PcNewsPage(Rect view)
        {
            var article = BrowserContent.news;
            Fill(view, Color.white);
            if (!article) return;

            const float designWidth = 1366, headerHeight = 55;
            const float mainX = 86, mainRight = 946, rightImageX = 1007, rightImageWidth = 303;
            const float textX = 98, blockGap = 22;
            float width = view.width - 17;
            float scale = Mathf.Min(width / designWidth, 1);
            float left = (width - designWidth * scale) * .5f;

            Rect At(float x, float y, float w, float h) => new(left + x * scale, y * scale, w * scale, h * scale);
            int Size(float points) => Mathf.Max(1, Mathf.RoundToInt(points * scale));

            int titleSize = ReaderSize(Size(51)), bodySize = ReaderSize(Size(19));
            float titleY = article.topAd ? 193 : 86;
            float categoryHeight = string.IsNullOrEmpty(article.category) ? 0 :
                Height(article.category, (mainRight - mainX) * scale, Face.Sans, bodySize, true) / scale + 4;
            float titleHeight = Height(article.title, (mainRight - 92) * scale, Face.Sans, titleSize, true) / scale;
            float bylineY = titleY + categoryHeight + titleHeight + 10;
            float leadY = bylineY + 78;
            float textWidth = (mainRight - textX) * scale;
            float leadHeight = Height(article.lead, textWidth, Face.Sans, bodySize) / scale;
            float bodyStart = leadY + leadHeight + blockGap;
            float bodyEnd = bodyStart;
            foreach (var section in article.sections)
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
            var tab = ActivePcTab;
            tab.newsScroll = GUI.BeginScrollView(view, tab.newsScroll, new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)));

            Fill(new Rect(0, 0, width, headerHeight * scale), KronikaMasthead);
            if (article.logo) DrawNewsTexture(At(57, -11, 211, 86), article.logo);
            else Text(At(57, 0, 209, headerHeight), article.brand, Face.Serif, Size(33), KronikaYellow, false, TextAnchor.MiddleLeft);
            Fill(At(274, 31, 449, 2), KronikaYellow);
            DrawNewsTexture(At(757, 8, 465, 43), article.taglineFrame);
            Text(At(765, 8, 449, 43), article.tagline, Face.Serif, Size(24), KronikaYellow, false, TextAnchor.MiddleCenter);
            DrawNewsTexture(At(1247, 12, 34, 34), article.searchIcon);
            DrawNewsTexture(At(1303, 13, 31, 35), article.profileIcon);

            if (article.topAd)
            {
                DrawNewsTexture(At(77, 87, 1169, 80), article.topAd);
                DrawNewsTexture(At(928, 76, 402, 65), article.topAdFrame);
                Text(At(932, 76, 394, 65), article.topAdText, Face.System, Size(24), KronikaAdRed, true, TextAnchor.MiddleCenter);
            }

            Text(At(mainX, titleY, mainRight - mainX, categoryHeight), article.category, Face.Sans, bodySize, Color.black, true);
            Text(At(92, titleY + categoryHeight, mainRight - 92, titleHeight), article.title, Face.Sans, titleSize, Color.black, true);
            DrawNewsTexture(At(mainX, bylineY, 275, 33), article.authorBackground);
            float authorX = article.authorBackground ? 134 : mainX;
            Text(At(authorX, bylineY, 355 - authorX, 33), article.author, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleLeft);
            Text(At(mainX, bylineY + 46, 290, 19), article.publicationDate, Face.Sans, Size(13), Color.black);

            DrawNewsTexture(At(719, bylineY + 9, 227, 43), article.metricsBackground);
            Text(At(771, bylineY + 9, 47, 43), article.viewCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
            Text(At(890, bylineY + 9, 47, 43), article.likeCount, Face.Sans, Size(17), Color.black, false, TextAnchor.MiddleCenter);
            Text(At(textX, leadY, mainRight - textX, leadHeight), article.lead, Face.Sans, bodySize, Color.black);

            float y = bodyStart;
            foreach (var section in article.sections)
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
        }

        static void DrawNewsTexture(Rect rect, Texture2D texture)
        {
            if (texture) GUI.DrawTexture(rect, texture);
        }
    }
}