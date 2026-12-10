using UnityEngine;

namespace AreYouSure
{
    // Onat masthead pages: Pogoda (today's weather map) and Archiwum (years, months and the archived map of June 2005).
    // Both show the very same map.
    public sealed partial class AYSHud
    {
        const int OnatArchiveHover = -2, OnatWeatherHover = -3, ArchiveYearHover = 3000, ArchiveMonthHover = 3100;
        // Today in the game, as shown on the phone.
        const string OnatToday = "5 grudnia";
        const int ArchiveFirstYear = 2000, ArchiveLastYear = 2026;
        // The only archived material so far: the weather forecast of June 2005.
        const int ArchivedYear = 2005, ArchivedMonth = 6;
        static readonly string[] ArchiveMonths =
        {
            "Styczeń", "Luty", "Marzec", "Kwiecień", "Maj", "Czerwiec",
            "Lipiec", "Sierpień", "Wrzesień", "Październik", "Listopad", "Grudzień"
        };
        static readonly string[] ArchiveMonthsGenitive =
        {
            "stycznia", "lutego", "marca", "kwietnia", "maja", "czerwca",
            "lipca", "sierpnia", "września", "października", "listopada", "grudnia"
        };
        // Page chosen in the Onat masthead (Pogoda / Archiwum), or Desktop for none.
        PcPage onatNavClick = PcPage.Desktop;

        static string OnatArchiveAddress(AYSKronikaContent site) =>
            site ? site.address?.TrimEnd('/') + "/archiwum" : null;
        static string OnatArchiveEntryAddress(AYSKronikaContent site) =>
            site ? $"{OnatArchiveAddress(site)}/{ArchivedYear}/{ArchivedMonth:00}/pogoda" : null;
        static string OnatWeatherAddress(AYSKronikaContent site) =>
            site ? site.address?.TrimEnd('/') + "/pogoda" : null;

        // Masthead links only record the click; pages act on it once their scroll view is closed.
        bool TakeOnatNavClick()
        {
            var target = onatNavClick;
            onatNavClick = PcPage.Desktop;
            if (target == PcPage.Desktop || target == pcPage) return false;
            ActivePcTab.archiveScroll = Vector2.zero;
            GoPc(target, game.Channel);
            return true;
        }

        void PcOnatArchive(Rect view)
        {
            var site = BrowserContent.news;
            Fill(view, Color.white);
            if (!site) return;

            float width = view.width - 17;
            float scale = Mathf.Min(width / NewsDesignWidth, 1);
            float left = (width - NewsDesignWidth * scale) * .5f;
            Rect At(float x, float y, float w, float h) => new(left + x * scale, y * scale, w * scale, h * scale);
            int Size(float points) => Mathf.Max(1, Mathf.RoundToInt(points * scale));

            var tab = ActivePcTab;
            bool entry = pcPage == PcPage.NewsArchiveEntry, weather = pcPage == PcPage.NewsWeather;
            float pageHeight = (entry || weather ? 1010 : 620) * scale;
            tab.archiveScroll = BeginPcPageScroll(view, tab.archiveScroll,
                new Rect(0, 0, width, Mathf.Max(view.height, pageHeight)), PcDomain.Onat);
            bool openIndex = PcNewsMasthead(width, site, true);

            bool openArchive = false;
            int openYear = 0;
            bool openEntry = false;
            if (weather) OnatWeather(site, At, Size);
            else if (entry) openArchive = OnatArchiveEntry(site, At, Size);
            else OnatArchiveIndex(At, Size, out openYear, out openEntry);

            GUI.EndScrollView();
            if (TakeOnatNavClick()) return;
            if (openIndex)
            {
                tab.newsIndexScroll = Vector2.zero;
                GoPc(PcPage.NewsIndex, game.Channel);
            }
            else if (openArchive) GoPc(PcPage.NewsArchive, game.Channel);
            else if (openEntry) GoPc(PcPage.NewsArchiveEntry, game.Channel);
            else if (openYear != 0)
            {
                tab.archiveYear = openYear == tab.archiveYear ? 0 : openYear;
                game.audioRig?.UiTick();
            }
        }

        void OnatArchiveIndex(System.Func<float, float, float, float, Rect> At, System.Func<float, int> Size,
            out int openYear, out bool openEntry)
        {
            openYear = 0;
            openEntry = false;
            var tab = ActivePcTab;
            Text(At(86, 86, 900, 56), "Archiwum Onatu", Face.Sans, ReaderSize(Size(40)), Color.black, true);
            Text(At(88, 142, 900, 28), "Wybierz rok, a potem miesiąc.", Face.Sans, ReaderSize(Size(18)), Ink);
            Fill(At(86, 180, 1194, 2), KronikaMasthead);

            const int columns = 9;
            const float yearWidth = 120, yearHeight = 46, yearGap = 14;
            int count = ArchiveLastYear - ArchiveFirstYear + 1;
            for (int i = 0; i < count; i++)
            {
                int year = ArchiveLastYear - i;
                var cell = At(86 + i % columns * (yearWidth + yearGap), 202 + i / columns * (yearHeight + yearGap), yearWidth, yearHeight);
                bool selected = tab.archiveYear == year;
                float hover = PcHover(ArchiveYearHover + i, cell, 8f);
                Fill(cell, selected ? KronikaMasthead : Color.Lerp(Color32From(246, 241, 236), Color32From(252, 228, 214), hover));
                Stroke(cell, selected ? KronikaMasthead : KronikaImageBorder, 1);
                Text(cell, year.ToString(), Face.Sans, ReaderSize(Size(20)),
                    selected ? Color.white : Color.Lerp(Color.black, KronikaMasthead, hover), true, TextAnchor.MiddleCenter);
                if (Hit(cell)) openYear = year;
            }

            if (tab.archiveYear == 0) return;
            float monthsY = 202 + Mathf.Ceil(count / (float)columns) * (yearHeight + yearGap) + 26;
            Text(At(86, monthsY, 900, 36), $"Rok {tab.archiveYear}", Face.Sans, ReaderSize(Size(26)), Color.black, true);
            const float monthWidth = 186, monthHeight = 54, monthGap = 15;
            for (int m = 0; m < 12; m++)
            {
                var cell = At(86 + m % 6 * (monthWidth + monthGap), monthsY + 48 + m / 6 * (monthHeight + monthGap), monthWidth, monthHeight);
                bool available = tab.archiveYear == ArchivedYear && m + 1 == ArchivedMonth;
                float hover = available ? PcHover(ArchiveMonthHover + m, cell, 8f) : 0;
                Fill(cell, available ? Color.Lerp(Color.white, Color32From(252, 228, 214), hover) : Color32From(244, 244, 244));
                Stroke(cell, available ? KronikaMasthead : Color32From(222, 222, 222), 1);
                Text(cell, ArchiveMonths[m], Face.Sans, ReaderSize(Size(19)),
                    available ? Color.Lerp(Color.black, KronikaMasthead, hover) : Color32From(170, 170, 170), available, TextAnchor.MiddleCenter);
                if (available && Hit(cell)) openEntry = true;
            }
        }

        // The archived page of June 2005; returns true when the breadcrumb back to the archive is clicked.
        bool OnatArchiveEntry(AYSKronikaContent site, System.Func<float, float, float, float, Rect> At, System.Func<float, int> Size)
        {
            var crumb = At(88, 76, 120, 30);
            float hover = PcHover(ArchiveYearHover - 1, crumb, 8f);
            Text(crumb, "Archiwum", Face.Sans, ReaderSize(Size(17)), Color.Lerp(KronikaMasthead, Color.black, hover), true, TextAnchor.MiddleLeft);
            Fill(new Rect(crumb.x, crumb.yMax - 3, crumb.width * .72f, 1), WithAlpha(KronikaMasthead, .5f + .5f * hover));
            Text(At(196, 76, 600, 30), $"›   {ArchivedYear}   ›   {ArchiveMonths[ArchivedMonth - 1]}", Face.Sans, ReaderSize(Size(17)), Ink, false, TextAnchor.MiddleLeft);

            Text(At(86, 116, 1100, 56), "Pogoda", Face.Sans, ReaderSize(Size(40)), Color.black, true);
            Text(At(88, 172, 1100, 26), $"Materiał archiwalny z {ArchiveMonthsGenitive[ArchivedMonth - 1]} {ArchivedYear} r.", Face.Sans, ReaderSize(Size(16)), Ink);

            OnatWeatherMap(site.archiveMap, At(86, 214, 1194, 672), At(86, 900, 1194, 70), Size);
            return Hit(crumb);
        }

        // Today's forecast: the very same map as the archived one from June 2005, only dated today.
        void OnatWeather(AYSKronikaContent site, System.Func<float, float, float, float, Rect> At, System.Func<float, int> Size)
        {
            Text(At(86, 86, 1100, 56), "Pogoda", Face.Sans, ReaderSize(Size(40)), Color.black, true);
            Text(At(88, 142, 1100, 26), $"Prognoza na dziś, {OnatToday}", Face.Sans, ReaderSize(Size(16)), Ink);
            Fill(At(86, 180, 1194, 2), KronikaMasthead);
            OnatWeatherMap(site.weatherMap, At(86, 214, 1194, 672), At(86, 900, 1194, 70), Size);
        }

        // A temperature map fitted into frame, with the temperature written on every segment and the map's legend below.
        void OnatWeatherMap(AYSTemperatureMap map, Rect frame, Rect legend, System.Func<float, int> Size)
        {
            var texture = map ? map.Texture : null;
            if (!texture)
            {
                Fill(frame, Color32From(242, 242, 242));
                Stroke(frame, KronikaImageBorder, 1);
                Text(frame, "Mapa pogody — do uzupełnienia (Onat → Weather Map)", Face.Sans, ReaderSize(Size(18)),
                    Color32From(150, 150, 150), false, TextAnchor.MiddleCenter);
                return;
            }

            float fit = Mathf.Min(frame.width / texture.width, frame.height / texture.height);
            var image = new Rect(frame.center.x - texture.width * fit * .5f, frame.center.y - texture.height * fit * .5f,
                texture.width * fit, texture.height * fit);
            GUI.DrawTexture(image, texture, ScaleMode.StretchToFill);
            Stroke(image, KronikaImageBorder, 1);

            // Labels as on the printed maps: a dot in the middle of the region and the temperature above it.
            int labelSize = Mathf.Max(8, Mathf.RoundToInt(image.height * .05f));
            float dot = Mathf.Max(3, image.height * .019f);
            for (int i = 0; i < map.segments.Length; i++)
            {
                var segment = map.segments[i];
                if (segment == null || !segment.layer) continue;
                var point = map.LabelPoint(i);
                var at = new Vector2(image.x + point.x * image.width, image.y + point.y * image.height);
                Shape(new Rect(at.x - dot * .5f, at.y - dot * .5f, dot, dot), Color.black, dot * .5f);
                Text(new Rect(at.x - labelSize * 2.5f, at.y - dot - labelSize * 1.45f, labelSize * 5, labelSize * 1.4f),
                    $"{segment.temperature}°C", Face.Sans, labelSize, Color.black, false, TextAnchor.LowerCenter);
            }

            // Legend: one swatch per band of the map's own scale.
            var bands = map.scale;
            if (bands == null || bands.Length == 0) return;
            int legendSize = ReaderSize(Size(16));
            float x = legend.x, swatch = legend.height * .34f;
            var title = string.IsNullOrEmpty(map.legendTitle) ? "" : map.legendTitle + ":";
            if (title.Length > 0)
            {
                float titleWidth = Style(Face.Sans, legendSize, Color.black, true).CalcSize(new GUIContent(title)).x;
                Text(new Rect(x, legend.y, titleWidth + 4, swatch * 1.6f), title, Face.Sans, legendSize, Color.black, true, TextAnchor.MiddleLeft);
                x += titleWidth + swatch;
            }
            foreach (var band in bands)
            {
                if (band == null) continue;
                var label = AYSTemperatureMap.BandLabel(band);
                float labelWidth = Style(Face.Sans, legendSize, Ink).CalcSize(new GUIContent(label)).x;
                if (x + swatch * 1.5f + labelWidth > legend.xMax)
                {
                    x = legend.x;
                    legend.y += swatch * 1.9f;
                }
                var box = new Rect(x, legend.y + swatch * .3f, swatch * 1.6f, swatch);
                Fill(box, band.color);
                Stroke(box, Color.black, 1);
                Text(new Rect(box.xMax + swatch * .4f, legend.y, labelWidth + 4, swatch * 1.6f), label, Face.Sans, legendSize, Ink, false, TextAnchor.MiddleLeft);
                x = box.xMax + swatch * .4f + labelWidth + swatch * 1.2f;
            }
        }
    }
}
