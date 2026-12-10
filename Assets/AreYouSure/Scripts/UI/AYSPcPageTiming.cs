using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    sealed class AYSBrowserPlaceholderPage : ScriptableObject { }

    public sealed partial class AYSHud
    {
        readonly Dictionary<ScriptableObject, double> pcPageTimes = new();
        readonly Dictionary<object, AYSBrowserPlaceholderPage> timedAuxiliaryPages = new();
        readonly Dictionary<Story,AYSBrowserArticle> timedStories=new();
        ScriptableObject timedPcPage;
        double pcPageSampleTime;
        // Every page opened, with the round time it was opened at (for the reaction times in the play report).
        readonly List<(float time,ScriptableObject page)> pcVisits = new();
        // Search results clicked: sponsored ones and ordinary ones.
        int sponsoredClicks, organicClicks;
        internal void NoteSearchClick(bool sponsored){if(sponsored)sponsoredClicks++;else organicClicks++;}

        ScriptableObject VisiblePcPage()
        {
            if (!isActiveAndEnabled || !Application.isFocused || !game || game.Reviewing || game.HideGui ||
                game.Round == null || game.player.Busy || game.Paused || !PcBrowserVisible)
                return null;

            var station = game.PhoneOpen ? game.BehindPhone : game.Station;
            if (!station || station.source != Source.Computer || deviceOpen != station)
                return null;

            var content = BrowserContent;
            if (!content || !content.search || !content.research || !content.wiki) return null;

            if(pcPage==PcPage.ScenarioArticle && game.Current is Story article)
            {
                if(!timedStories.TryGetValue(article,out var page)){
                    page=ScriptableObject.CreateInstance<AYSBrowserArticle>();
                    page.hideFlags=HideFlags.HideAndDontSave;
                    page.name=page.title=article.title;
                    page.credibility=article.credibility;
                    page.length=article.length;
                    page.summary=article.summary;
                    page.lead=article.fragments.Length>0?article.fragments[0].text:string.Empty;
                    timedStories.Add(article,page);
                }
                return page;
            }
            var tab = ActivePcTab;
            return pcPage switch
            {
                PcPage.Search => content.search,
                PcPage.SearchPlaceholder => TimedAuxiliaryPage(tab.result),
                PcPage.ResearchArchive => content.research,
                PcPage.WeatherReport => tab.article ? tab.article : content.research.fallbackReport,
                PcPage.ResearchAuthor => TimedAuxiliaryPage(tab.researchAuthor),
                PcPage.WikiArticle => content.WikiArticleFor(tab.result),
                PcPage.NewsIndex or PcPage.NewsArchive or PcPage.NewsArchiveEntry or PcPage.NewsWeather => content.news,
                PcPage.NewsArticle => tab.article ? tab.article : content.news?.fallbackArticle,
                _ => null
            };
        }

        static string PcPageReportTitle(ScriptableObject page)
        {
            string title = page switch
            {
                AYSPikiwediaContent wiki => $"{wiki.brand} · {wiki.Title}",
                AYSReviewedArticle article => article.Title,
                AYSBrowserSearchContent search => search.brand,
                AYSResearchArchiveContent archive => archive.brand,
                AYSKronikaContent news => news.brand,
                _ => page.name
            };
            return string.IsNullOrWhiteSpace(title) ? page.name : title;
        }

        AYSBrowserPlaceholderPage TimedAuxiliaryPage(object entry)
        {
            if (entry == null) return null;
            if (timedAuxiliaryPages.TryGetValue(entry, out var page)) return page;
            page = ScriptableObject.CreateInstance<AYSBrowserPlaceholderPage>();
            page.hideFlags = HideFlags.HideAndDontSave;
            page.name = entry switch
            {
                AYSBrowserSearchResult result => $"{result.site} / {result.title}",
                AYSResearchAuthor author => $"{BrowserContent.research.brand} / {author.name}",
                _ => string.Empty
            };
            timedAuxiliaryPages.Add(entry,page);
            return page;
        }

        internal void UpdatePcPageTiming() => SamplePcPageTime(VisiblePcPage());
        internal void StopPcPageTiming() => SamplePcPageTime(null);

        void SamplePcPageTime(ScriptableObject page)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (timedPcPage && pcPageTimes.TryGetValue(timedPcPage, out double previous))
                pcPageTimes[timedPcPage] = previous + now - pcPageSampleTime;

            if (page && page != timedPcPage) pcVisits.Add((game ? game.RoundTime : 0, page));
            timedPcPage = page;
            pcPageSampleTime = now;
            if (page) pcPageTimes.TryAdd(page, 0);
        }

        void OnApplicationFocus(bool focused)
        {
            if(focused)return;
            StopPcPageTiming();
            StopMediaExposure();
        }

        internal void ResetPcPageTimes()
        {
            timedPcPage = null;
            pcPageTimes.Clear();
            pcVisits.Clear();
            sponsoredClicks = organicClicks = 0;
            foreach (var page in timedAuxiliaryPages.Values) Destroy(page);
            timedAuxiliaryPages.Clear();
            foreach(var page in timedStories.Values)Destroy(page);
            timedStories.Clear();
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
