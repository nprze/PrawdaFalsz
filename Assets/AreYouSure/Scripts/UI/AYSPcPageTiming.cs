using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSBrowserPlaceholderPage : ScriptableObject { }

    public sealed partial class AYSHud
    {
        readonly Dictionary<ScriptableObject, double> pcPageTimes = new();
        readonly Dictionary<AYSBrowserSearchResult, AYSBrowserPlaceholderPage> timedPlaceholders = new();
        ScriptableObject timedPcPage;
        double pcPageSampleTime;

        ScriptableObject VisiblePcPage()
        {
            if (!isActiveAndEnabled || !Application.isFocused || !game || game.Reviewing || game.HideGui ||
                game.Round == null || !game.Station || game.Station.source != Source.Computer ||
                deviceOpen != game.Station || game.player.Busy || game.Paused ||
                !PcBrowserVisible)
                return null;

            var content = BrowserContent;
            if (!content || !content.search || !content.research || !content.wiki) return null;

            var tab = ActivePcTab;
            return pcPage switch
            {
                PcPage.Search => content.search,
                PcPage.SearchPlaceholder => TimedPlaceholder(tab.result),
                PcPage.ResearchArchive => content.research,
                PcPage.WeatherReport => tab.article ? tab.article : content.research.fallbackReport,
                PcPage.WikiArticle => content.wiki,
                PcPage.NewsIndex or PcPage.NewsArchive or PcPage.NewsArchiveEntry or PcPage.NewsWeather => content.news,
                PcPage.NewsArticle => tab.article ? tab.article : content.news?.fallbackArticle,
                PcPage.AtlasIndex => content.atlas,
                PcPage.AtlasArticle => tab.article,
                _ => null
            };
        }

        AYSBrowserPlaceholderPage TimedPlaceholder(AYSBrowserSearchResult result)
        {
            if (result == null) return null;
            if (timedPlaceholders.TryGetValue(result, out var page)) return page;
            page = ScriptableObject.CreateInstance<AYSBrowserPlaceholderPage>();
            page.hideFlags = HideFlags.HideAndDontSave;
            page.name = $"{result.site} / {result.title}";
            timedPlaceholders.Add(result,page);
            return page;
        }

        internal void UpdatePcPageTiming() => SamplePcPageTime(VisiblePcPage());

        void SamplePcPageTime(ScriptableObject page)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (timedPcPage && pcPageTimes.TryGetValue(timedPcPage, out double previous))
                pcPageTimes[timedPcPage] = previous + now - pcPageSampleTime;

            timedPcPage = page;
            pcPageSampleTime = now;
            if (page) pcPageTimes.TryAdd(page, 0);
        }

        void OnApplicationFocus(bool focused)
        {
            if(focused)return;
            SamplePcPageTime(null);
            StopMediaExposure();
        }

        internal void ResetPcPageTimes()
        {
            timedPcPage = null;
            pcPageTimes.Clear();
            foreach (var page in timedPlaceholders.Values) Destroy(page);
            timedPlaceholders.Clear();
        }

        internal ArticleReadingSummary[] GetReadArticleSummaries()
        {
            UpdatePcPageTiming();
            var reports = new List<ArticleReadingSummary>();
            foreach (var (page,seconds) in pcPageTimes)
            {
                if (page is not AYSReviewedArticle article || seconds <= article.ReadingThreshold) continue;
                reports.Add(new ArticleReadingSummary
                {
                    title=article.Title,
                    summary=article.GetSummary(),
                    seconds=seconds
                });
            }
            reports.Sort((first,second)=>second.seconds.CompareTo(first.seconds));
            return reports.ToArray();
        }

        internal void LogPcPageTimes()
        {
            UpdatePcPageTiming();
            if (pcPageTimes.Count == 0) return;

            var report = new StringBuilder("Przesmyk • Czas na stronach");
            foreach (var (page, seconds) in pcPageTimes)
                report.Append($"\n{(page is AYSReviewedArticle article ? article.Title : page.name)} — {seconds:F2} s");
            Debug.Log(report.ToString(), this);
        }
    }
}
