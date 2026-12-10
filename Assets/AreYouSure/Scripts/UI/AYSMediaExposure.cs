using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Video;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        readonly Dictionary<(int channel,Story story),double> radioTimes=new();
        readonly Dictionary<(int channel,VideoClip clip),double> televisionTimes=new();
        readonly Dictionary<PostSO,double> postTimes=new();
        readonly Dictionary<(AccountSO profile,ScriptableObject pcPage),double> profileTimes=new();
        // How many times each profile was opened (a new visit starts whenever another profile, or the feed, was shown in between).
        readonly Dictionary<AccountSO,int> profileVisits=new();
        AccountSO lastProfileShown;
        // When each post was first on screen (round time), and which posts had their comments opened.
        readonly Dictionary<PostSO,float> postFirstSeen=new();
        readonly HashSet<PostSO> commentsOpened=new();
        internal void NoteCommentsOpened(PostSO post){if(post)commentsOpened.Add(post);}
        readonly HashSet<PostSO> shownPosts=new();
        (int channel,Story story) shownRadio;
        (int channel,VideoClip clip) shownFilm;
        AccountSO shownProfile;
        ScriptableObject shownPcPage;
        double mediaSampleTime;
        double phoneAloneSeconds;
        readonly Dictionary<Source,double> phoneOverlapTimes=new();
        bool shownPhone;
        Source? shownAlongsidePhone;
        // Tower Stack only runs on the raised phone; its time is split like the phone's: alone, or with another device behind.
        double towerAloneSeconds;
        readonly Dictionary<Source,double> towerOverlapTimes=new();
        bool shownTower;

        bool CanObserveMedia=>Event.current.type==EventType.Repaint && Application.isFocused &&
            !game.Paused && !game.Reviewing;

        void BeginMediaObservation()
        {
            if(Event.current.type!=EventType.Repaint)return;
            StopMediaExposure();
            if(!CanObserveMedia || !game.PhoneOpen)return;

            shownPhone=true;
            shownTower=phonePage==PhonePage.TowerStack && tower!=null;
            var background=game.BehindPhone;
            if(background && !game.player.Busy)shownAlongsidePhone=background.source;
            shownPcPage=VisiblePcPage();
        }

        void ObserveRadio(int channel,Story story)
        {
            if(CanObserveMedia)shownRadio=(channel,story);
        }

        void ObserveTelevision(AYSTelevision television)
        {
            if(CanObserveMedia && television.TryGetPlayingFilm(out int channel,out var clip))
                shownFilm=(channel,clip);
        }

        void ObservePhoneSocial(PostSO[] posts,List<PostRect> postRects,Rect view,Vector2 scroll,AccountSO profile)
        {
            if(!CanObserveMedia)return;
            shownProfile=profile;
            if(profile!=lastProfileShown)
            {
                if(profile)
                {
                    profileVisits.TryGetValue(profile,out int visits);
                    profileVisits[profile]=visits+1;
                }
                lastProfileShown=profile;
            }
            var visible=new Rect(scroll,view.size);
            for(int i=0;i<posts.Length;i++)
            {
                if(!string.IsNullOrWhiteSpace(posts[i].text) && visible.Overlaps(postRects[i].ContentRect))
                {
                    shownPosts.Add(posts[i]);
                    postFirstSeen.TryAdd(posts[i],game.RoundTime);
                }
            }
        }

        void FlushMediaExposure()
        {
            double now=Time.realtimeSinceStartupAsDouble;
            double seconds=now-mediaSampleTime;
            mediaSampleTime=now;
            if(seconds<=0)return;
            RecordActivity(seconds);

            if(shownRadio.story!=null)AddMediaTime(radioTimes,shownRadio,seconds);
            if(shownFilm.clip)AddMediaTime(televisionTimes,shownFilm,seconds);
            foreach(var post in shownPosts)AddMediaTime(postTimes,post,seconds);
            if(shownProfile)AddMediaTime(profileTimes,(shownProfile,shownPcPage),seconds);
            if(shownPhone)
            {
                if(shownAlongsidePhone is Source device)AddMediaTime(phoneOverlapTimes,device,seconds);
                else phoneAloneSeconds+=seconds;
            }
            if(shownTower)
            {
                if(shownAlongsidePhone is Source device)AddMediaTime(towerOverlapTimes,device,seconds);
                else towerAloneSeconds+=seconds;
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
            shownRadio=default;
            shownFilm=default;
            shownPosts.Clear();
            shownProfile=null;
            shownPcPage=null;
            shownPhone=false;
            shownAlongsidePhone=null;
            shownTower=false;
        }

        internal void ResetMediaExposure()
        {
            StopMediaExposure();
            radioTimes.Clear();
            televisionTimes.Clear();
            postTimes.Clear();
            profileTimes.Clear();
            profileVisits.Clear();
            lastProfileShown=null;
            postFirstSeen.Clear();
            commentsOpened.Clear();
            phoneAloneSeconds=0;
            phoneOverlapTimes.Clear();
            towerAloneSeconds=0;
            towerOverlapTimes.Clear();
            ResetActivity();
        }

        internal void LogMediaExposure()
        {
            FlushMediaExposure();
            var articles=GetReadArticleSummaries();
            if(articles.Length==0 && radioTimes.Count==0 && televisionTimes.Count==0 && postTimes.Count==0 && profileTimes.Count==0 &&
                phoneAloneSeconds<=0 && phoneOverlapTimes.Count==0 && towerAloneSeconds<=0 && towerOverlapTimes.Count==0)return;

            var summary=new StringBuilder("Podsumowanie materiałów");
            foreach(var article in articles)
            {
                AppendMediaHeader(summary,$"Artykuł · {article.title}",$"Czas czytania: {article.seconds:F2} s");
                summary.AppendLine(article.summary);
            }
            foreach(var pair in radioTimes.OrderByDescending(pair=>pair.Value))
            {
                var (channel,story)=pair.Key;
                string introduction=story.fragments?.FirstOrDefault()?.text;
                AppendMediaHeader(summary,$"Radio · FM {AYSGame.Frequencies[channel]:0.0} MHz · {story.title}",
                    $"Czas odbioru: {pair.Value:F2} s");
                summary.AppendLine(AYSReviewedArticle.FormatSummary(story.credibility,story.summary,introduction));
            }
            foreach(var pair in televisionTimes.OrderByDescending(pair=>pair.Value))
            {
                var (channel,clip)=pair.Key;
                AppendMediaHeader(summary,$"Telewizja · Kanał {channel+1} · {clip.name}",$"Czas odtwarzania: {pair.Value:F2} s");
            }
            foreach(var pair in postTimes.OrderByDescending(pair=>pair.Value))
            {
                var account=pair.Key.Account;
                AppendMediaHeader(summary,$"Post · {account.fullName} ({account.nick})",$"Czas na ekranie: {pair.Value:F2} s");
                summary.AppendLine(pair.Key.text);
            }
            foreach(var pair in profileTimes.OrderByDescending(pair=>pair.Value))
            {
                var (profile,page)=pair.Key;
                string heading=$"Profil · {profile.fullName} ({profile.nick})";
                if(page)heading+=$" + strona na komputerze · {PcPageReportTitle(page)}";
                string duration=page?"Czas równocześnie":"Czas na profilu bez strony na komputerze";
                AppendMediaHeader(summary,heading,$"{duration}: {pair.Value:F2} s");
            }
            if(phoneAloneSeconds>0 || phoneOverlapTimes.Count>0)
            {
                double concurrent=phoneOverlapTimes.Values.Sum();
                AppendMediaHeader(summary,"Telefon",$"Czas na telefonie: {phoneAloneSeconds+concurrent:F2} s");
                summary.AppendLine($"Bez innego urządzenia: {phoneAloneSeconds:F2} s");
                foreach(var pair in phoneOverlapTimes.OrderByDescending(pair=>pair.Value))
                    summary.AppendLine($"Z urządzeniem „{AYSStation.Label(pair.Key)}” w tle: {pair.Value:F2} s");
            }
            if(towerAloneSeconds>0 || towerOverlapTimes.Count>0)
            {
                double concurrent=towerOverlapTimes.Values.Sum();
                AppendMediaHeader(summary,"Gra · Tower Stack",$"Czas gry: {towerAloneSeconds+concurrent:F2} s");
                summary.AppendLine($"Tylko telefon przed sobą: {towerAloneSeconds:F2} s");
                foreach(var pair in towerOverlapTimes.OrderByDescending(pair=>pair.Value))
                    summary.AppendLine($"Podczas interakcji z „{AYSStation.Label(pair.Key)}” w tle: {pair.Value:F2} s");
            }
            Debug.Log(summary.ToString(),this);
        }

        static void AppendMediaHeader(StringBuilder summary,string title,string time)
        {
            summary.AppendLine().AppendLine().AppendLine(title).AppendLine(time);
        }
    }
}
