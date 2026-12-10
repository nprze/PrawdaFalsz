using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        readonly Dictionary<(Source source,int channel,Story story),double> broadcastTimes = new();
        readonly Dictionary<PostSO,double> postTimes = new();
        readonly Dictionary<AccountSO,double> profileTimes = new();
        readonly HashSet<PostSO> shownPosts = new();
        (Source source,int channel,Story story) shownBroadcast;
        AccountSO shownProfile;
        double mediaSampleTime;
        double phoneAloneSeconds;
        readonly Dictionary<Source,double> phoneOverlapTimes=new();
        bool shownPhone;
        Source? shownAlongsidePhone;

        PostSO[] measuredFeed, measuredPosts;
        AccountSO measuredProfile;
        List<PostRect> measuredPostRects;
        float measuredFeedWidth;

        void ObserveRoundMedia(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;

            StopMediaExposure();
            if(!Application.isFocused || game.Paused || game.Reviewing)return;

            bool deviceVisible=game.Station&&!game.player.Busy&&deviceOpen==game.Station;
            shownPhone=game.PhoneOpen;
            if(shownPhone&&deviceVisible)shownAlongsidePhone=game.Station.source;
            if(!deviceVisible || enlargedStory!=null)return;

            var source=game.Station.source;
            if(source is Source.Radio or Source.TV)
            {
                var story=game.Current;
                if(story!=null)shownBroadcast=(source,game.Channel,story);
            }
            else if(source==Source.Computer && PcVisiblePage==PcPage.Social)
            {
                ObserveSocialFeed(w,h);
            }
        }

        void ObserveSocialFeed(float w,float h)
        {
            var browser=BrowserContent;
            if(!browser || !browser.search || !browser.research || !browser.wiki || !game.CurrentFeed)return;
            var posts=game.CurrentFeed.Posts;
            if(posts==null)return;

            // Both views use the same viewport. A profile starts with its bio and shows only that author's posts.
            const float desktopSideMargin=44, desktopTopMargin=57, desktopBottomMargin=46;
            const float feedTop=150;
            float width=(w-2*desktopSideMargin)*.3f;
            float height=h-desktopTopMargin-desktopBottomMargin-feedTop;
            shownProfile=CurrentlySelectedUser;
            if(measuredFeed!=posts || measuredFeedWidth!=width || measuredProfile!=shownProfile)
            {
                measuredFeed=posts;
                measuredFeedWidth=width;
                measuredProfile=shownProfile;
                measuredPosts=shownProfile?posts.Where(post=>post.Account==shownProfile).ToArray():posts;
                float firstPostY=shownProfile?CalcUserProfileHeight(shownProfile,Vector2.zero,width,out _):0;
                CalcAllPostsHeight(measuredPosts,new Vector2(0,firstPostY),width,out measuredPostRects);
            }

            var scroll=shownProfile?UserScroll:SocialScroll;
            var viewport=new Rect(scroll.x,scroll.y,width+50,height);
            for(int i=0;i<measuredPosts.Length;i++)
            {
                var post=measuredPosts[i];
                if(!string.IsNullOrWhiteSpace(post.text) && viewport.Overlaps(measuredPostRects[i].ContentRect))
                    shownPosts.Add(post);
            }
        }

        void FlushMediaExposure()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            double seconds=now-mediaSampleTime;
            mediaSampleTime=now;
            if(seconds<=0)return;

            if(shownBroadcast.story!=null)AddMediaTime(broadcastTimes,shownBroadcast,seconds);
            foreach(var post in shownPosts)AddMediaTime(postTimes,post,seconds);
            if(shownProfile)AddMediaTime(profileTimes,shownProfile,seconds);
            if(shownPhone)
            {
                if(shownAlongsidePhone is Source device)AddMediaTime(phoneOverlapTimes,device,seconds);
                else phoneAloneSeconds+=seconds;
            }
        }

        static void AddMediaTime<T>(Dictionary<T,double> totals,T key,double seconds)
        {
            totals.TryGetValue(key,out double previous);
            totals[key]=previous+seconds;
        }

        internal void StopMediaExposure()
        {
            FlushMediaExposure();
            shownBroadcast=default;
            shownPosts.Clear();
            shownProfile=null;
            shownPhone=false;
            shownAlongsidePhone=null;
        }

        internal void ResetMediaExposure()
        {
            StopMediaExposure();
            broadcastTimes.Clear();
            postTimes.Clear();
            profileTimes.Clear();
            phoneAloneSeconds=0;
            phoneOverlapTimes.Clear();
            measuredFeed=null;
            measuredPosts=null;
            measuredProfile=null;
            measuredPostRects=null;
        }

        internal void LogMediaExposure()
        {
            FlushMediaExposure();
            var articles=GetReadArticleSummaries();
            if(articles.Length==0 && broadcastTimes.Count==0 && postTimes.Count==0 && profileTimes.Count==0 &&
                phoneAloneSeconds<=0 && phoneOverlapTimes.Count==0)return;

            var summary=new StringBuilder("Podsumowanie materiałów");
            foreach(var article in articles)
            {
                AppendMediaHeader(summary,$"Artykuł · {article.title}",$"Czas czytania: {article.seconds:F2} s");
                summary.AppendLine(article.summary);
            }
            foreach(var pair in broadcastTimes.OrderByDescending(pair=>pair.Value))
            {
                var (source,channel,story)=pair.Key;
                string medium=source==Source.Radio?$"Radio · FM {AYSGame.Frequencies[channel]:0.0} MHz":$"Telewizja · {ChannelName[channel]}";
                string introduction=story.fragments?.FirstOrDefault()?.text;
                AppendMediaHeader(summary,$"{medium} · {story.title}",$"Czas odbioru: {pair.Value:F2} s");
                summary.AppendLine(AYSReviewedArticle.FormatSummary(story.credibility,story.summary,introduction));
            }
            foreach(var pair in postTimes.OrderByDescending(pair=>pair.Value))
            {
                var account=pair.Key.Account;
                AppendMediaHeader(summary,$"Post · {account.fullName} ({account.nick})",$"Czas na ekranie: {pair.Value:F2} s");
                summary.AppendLine(pair.Key.text);
            }
            foreach(var pair in profileTimes.OrderByDescending(pair=>pair.Value))
                AppendMediaHeader(summary,$"Profil · {pair.Key.fullName} ({pair.Key.nick})",$"Czas na profilu: {pair.Value:F2} s");
            if(phoneAloneSeconds>0 || phoneOverlapTimes.Count>0)
            {
                double concurrent=phoneOverlapTimes.Values.Sum();
                AppendMediaHeader(summary,"Telefon",$"Czas na telefonie: {phoneAloneSeconds+concurrent:F2} s");
                summary.AppendLine($"Bez innego urządzenia: {phoneAloneSeconds:F2} s");
                foreach(var pair in phoneOverlapTimes.OrderByDescending(pair=>pair.Value))
                    summary.AppendLine($"Równocześnie z urządzeniem „{AYSStation.Label(pair.Key)}”: {pair.Value:F2} s");
            }
            Debug.Log(summary.ToString(),this);
        }

        static void AppendMediaHeader(StringBuilder summary,string title,string time)
        {
            summary.AppendLine().AppendLine().AppendLine(title).AppendLine(time);
        }
    }
}
