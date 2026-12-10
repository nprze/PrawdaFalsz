using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    // Report written at the end of the round, once the player has answered the brother's last message.
    // It reads what AYSPcPageTiming and AYSMediaExposure gathered (times, first sightings, visits, clicks) and turns it
    // into conclusions about how the player dealt with information: what distracted them, whether, where and how fast
    // they verified, what kind of posts held their attention, and whether their answer was backed by what they checked.
    // The conclusions are summed up in a player profile. The report is shown next to the phone on the end screen,
    // and also goes to the Console and to a text file in Application.persistentDataPath/Raporty.
    public sealed partial class AYSHud
    {
        // Thresholds of the conclusions, in seconds (or a share where named so).
        const double MinigameLong=60, MinigameShare=.2, MinigameNoticed=20, MinigameAlongside=15;
        const double WikiLong=20, VerificationShort=10;
        const double ProfileQuick=3, ProfileCareful=8; const int ProfileVisitsQuick=3;
        const double PostSkim=2; const int PostsSkimmed=5;
        const double SocialShare=.5, ComputerShareLow=.1;
        const double PhoneAlongsideShare=.5, TvNewsWatched=15, TvAdsLong=60, RadioLong=30;
        // A doubtful post counts as checked when a source page is opened within this time after it was first seen.
        const float ReactionWindow=60;
        const double FluffLong=30; const int CommentsReadMany=3;

        // Index of the 'I don't know' reply in AYSPhone.EndingAnswers.
        const int AnswerUnsure=2;

        sealed class Finding
        {
            public string title, detail;
            public bool good;
        }

        sealed class PlayReport
        {
            public string profile, profileDescription, text;
            public readonly List<Finding> findings=new();
        }

        PlayReport playReport;
        Vector2 playReportScroll;

        PlayReport CreatePlayReport(double roundSeconds,int answer)
        {
            var report=BuildPlayReport(roundSeconds,answer);
            Debug.Log(report.text,this);
            try
            {
                var folder=Path.Combine(Application.persistentDataPath,"Raporty");
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,$"raport_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                File.WriteAllText(file,report.text,Encoding.UTF8);
                Debug.Log($"Raport zapisany: {file}",this);
            }
            catch(Exception e)
            {
                Debug.LogWarning($"Nie udało się zapisać raportu: {e.Message}",this);
            }
            playReportScroll=Vector2.zero;
            return report;
        }

        PlayReport BuildPlayReport(double roundSeconds,int answer)
        {
            FlushMediaExposure();
            UpdatePcPageTiming();
            roundSeconds=Math.Max(roundSeconds,1);

            // What was gathered, summed up per kind of material.
            double computer=pcPageTimes.Values.Sum();
            double wiki=pcPageTimes.Where(pair=>pair.Key is AYSPikiwediaContent).Sum(pair=>pair.Value);
            double reliableWiki=pcPageTimes
                .Where(pair=>pair.Key is AYSPikiwediaContent { credibility: AYSMaterialClassification.Truth })
                .Sum(pair=>pair.Value);
            double truth=ArticleTime(AYSMaterialClassification.Truth);
            double disinformation=ArticleTime(AYSMaterialClassification.Disinformation);
            double offTopic=ArticleTime(AYSMaterialClassification.OffTopic);
            double phone=phoneAloneSeconds+phoneOverlapTimes.Values.Sum();
            double phoneAlongside=phoneOverlapTimes.Values.Sum();
            double tower=towerAloneSeconds+towerOverlapTimes.Values.Sum();
            double towerAlongside=towerOverlapTimes.Values.Sum();
            double tvNews=0,tvAds=0;
            foreach(var pair in televisionTimes)
            {
                if(game.television && game.television.IsNews(pair.Key.clip))tvNews+=pair.Value;
                else tvAds+=pair.Value;
            }
            double radio=radioTimes.Values.Sum();
            int profilesOpened=profileVisits.Values.Sum();
            double profileTime=profileTimes.Values.Sum();
            double profileAverage=profilesOpened>0?profileTime/profilesOpened:0;
            int postsSeen=postTimes.Count;
            int postsSkimmed=postTimes.Values.Count(t=>t<PostSkim);
            double PostTime(PostKind kind)=>postTimes.Where(p=>p.Key.Kind==kind).Sum(p=>p.Value);
            double reliablePosts=PostTime(PostKind.Reliable);
            double doubtfulPosts=PostTime(PostKind.Disinformation)+PostTime(PostKind.Clickbait);
            double fluffPosts=PostTime(PostKind.Fluff);
            int doubtfulCommentsRead=commentsOpened.Count(p=>p.Kind is PostKind.Disinformation or PostKind.Clickbait);

            // Reactions: after a doubtful post was first seen, was a source page opened within ReactionWindow?
            var doubtfulSeen=postFirstSeen.Where(p=>p.Key.Kind is PostKind.Disinformation or PostKind.Clickbait)
                .OrderBy(p=>p.Value).ToList();
            var reactions=new List<float>();
            foreach(var (post,seen) in doubtfulSeen)
            {
                foreach(var (time,page) in pcVisits)
                {
                    if(time<seen || !IsSourcePage(page))continue;
                    if(time-seen<=ReactionWindow)reactions.Add(time-seen);
                    break;
                }
            }
            int checkedPosts=reactions.Count;
            bool verifiedAnywhere=pcVisits.Any(v=>IsSourcePage(v.page)) || tvNews>=TvNewsWatched;
            var tvPost=postFirstSeen.Keys.FirstOrDefault(p=>p.StartsTvNews);

            var report=new PlayReport();
            void Add(bool good,string title,string detail)=>report.findings.Add(new Finding{good=good,title=title,detail=detail});

            // The answer to the brother. The report does not judge whether the brother's claim is true; it says whether
            // the player had gathered enough to answer (sources beyond the feed) and how they answered.
            var sources=new List<string>();
            int pagesOpened=pcVisits.Where(v=>IsSourcePage(v.page)).Select(v=>v.page).Distinct().Count();
            if(pagesOpened>0)sources.Add($"{pagesOpened} {(pagesOpened==1?"strona":"stron(y)")} w przeglądarce");
            if(tvNews>=TvNewsWatched)sources.Add("wiadomości w telewizji");
            if(profilesOpened>0)sources.Add("profile autorów");
            if(commentsOpened.Count>0)sources.Add("komentarze pod postami");
            string checkedList=string.Join(", ",sources);
            string answered=answer>=0&&answer<EndingAnswers.Length?$"Odpowiedział: „{EndingAnswers[answer]}”":"Nie odpowiedział";
            bool decisive=answer>=0 && answer!=AnswerUnsure;
            if(verifiedAnywhere && decisive)
                Add(true,"Odpowiedź po zebraniu informacji",
                    $"Przed odpowiedzią gracz sprawdził: {checkedList}. Miał podstawy, by wyrobić sobie zdanie. {answered}.");
            else if(verifiedAnywhere)
                Add(true,"Wstrzymanie się po zebraniu informacji",
                    $"Gracz sprawdził: {checkedList}, ale nie rozstrzygnął sprawy. {answered}.");
            else if(decisive)
                Add(false,"Zdecydowana odpowiedź bez sprawdzenia",
                    $"Poza feedem gracz nie zajrzał do żadnego źródła{(sources.Count>0?$" (przejrzał tylko: {checkedList})":"")}, więc miał za mało informacji, by rozstrzygnąć sprawę. Mimo to odpowiedział zdecydowanie. {answered}.");
            else
                Add(true,"Przyznanie, że brakuje informacji",
                    $"Gracz nie sprawdził źródeł poza feedem i nie rozstrzygał sprawy na ślepo. {answered}.");

            // Reacting to doubtful posts.
            if(doubtfulSeen.Count>0)
            {
                if(checkedPosts*2>=doubtfulSeen.Count)
                    Add(true,"Szybka reakcja na wątpliwe posty",
                        $"Po {checkedPosts} z {doubtfulSeen.Count} wątpliwych postów w ciągu {ReactionWindow:F0} s otwarte zostało źródło (średnio po {reactions.Average():F0} s).");
                else if(checkedPosts>0)
                    Add(false,"Rzadka reakcja na wątpliwe posty",$"Tylko po {checkedPosts} z {doubtfulSeen.Count} wątpliwych postów gracz sięgnął do źródła.");
                else
                    Add(false,"Brak reakcji na wątpliwe posty",$"Gracz widział {doubtfulSeen.Count} wątpliwych postów i po żadnym nie sprawdził źródła.");
            }
            if(tvPost)
            {
                if(tvNews>=TvNewsWatched)Add(true,"Sprawdzenie materiału z TV","Po poście wzywającym do włączenia telewizji gracz obejrzał wiadomości i mógł sam ocenić mapę.");
                else Add(false,"Post o TV bez sprawdzenia","Gracz widział post o wiadomościach w telewizji, ale ich nie obejrzał.");
            }

            // What kind of posts held the attention.
            if(doubtfulPosts>0 || reliablePosts>0)
            {
                if(doubtfulPosts>reliablePosts)
                    Add(false,"Więcej uwagi dla sensacji niż dla rzetelnych postów",$"{doubtfulPosts:F0} s na postach z dezinformacją lub clickbaitem wobec {reliablePosts:F0} s na rzetelnych.");
                else
                    Add(true,"Uwaga skupiona na rzetelnych postach",$"{reliablePosts:F0} s na rzetelnych postach wobec {doubtfulPosts:F0} s na dezinformacji i clickbaitach.");
            }
            if(fluffPosts>=FluffLong)
                Add(false,"Dużo czasu na lekkich treściach",$"{fluffPosts:F0} s na żartach i postach niezwiązanych ze sprawą.");
            if(commentsOpened.Count>=CommentsReadMany)
                Add(true,"Czytanie komentarzy",$"Komentarze otwarte pod {commentsOpened.Count} postami ({doubtfulCommentsRead} wątpliwymi) – sprawdzanie reakcji i sprostowań innych.");

            // Distraction: the mini game.
            if(tower>=MinigameLong || tower>=roundSeconds*MinigameShare)
                Add(false,"Długi czas spędzony w minigrach",
                    $"{tower:F0} s w Tower Stack ({Share(tower,roundSeconds)} rundy) – bardzo łatwe rozpraszanie się atrakcyjnymi lub zabawnymi treściami.");
            else if(tower>=MinigameNoticed)
                Add(false,"Krótkie ucieczki w minigrę",$"{tower:F0} s w Tower Stack – chwilowe rozproszenie, bez dużego wpływu na resztę rundy.");
            if(towerAlongside>=MinigameAlongside)
                Add(false,"Minigra w trakcie innych czynności",
                    $"{towerAlongside:F0} s gry przy otwartym innym urządzeniu – uwaga dzielona między rozrywkę a sprawdzanie informacji.");

            // Verification in trusted sources.
            if(reliableWiki>=WikiLong)
                Add(true,"Długi czas na rzetelnych hasłach Pikiwedii",
                    $"{reliableWiki:F0} s – sugeruje czytanie treści i weryfikację informacji o mapach pogodowych w zaufanym źródle.");
            if(computer<=0)
                Add(false,"Brak weryfikacji w przeglądarce","Komputer nie został użyty – informacje z feedu i mediów nie były sprawdzane w innych źródłach.");
            else if(computer<VerificationShort)
                Add(false,"Pobieżne sprawdzanie w przeglądarce",$"Tylko {computer:F0} s w przeglądarce – za mało, by porównać źródła.");
            if(truth>0 || disinformation>0)
            {
                if(truth>=disinformation)
                    Add(true,"Czytanie rzetelnych materiałów",$"{truth:F0} s na materiałach prawdziwych wobec {disinformation:F0} s na dezinformacji.");
                else
                    Add(false,"Więcej czasu na dezinformacji niż na rzetelnych źródłach",$"{disinformation:F0} s na dezinformacji wobec {truth:F0} s na materiałach prawdziwych.");
            }
            if(offTopic>=Math.Max(truth+disinformation,VerificationShort))
                Add(false,"Czytanie treści nie na temat",$"{offTopic:F0} s na materiałach niezwiązanych ze sprawą map pogodowych.");
            if(sponsoredClicks>0)
                Add(false,"Klikanie wyników sponsorowanych",$"{sponsoredClicks} z {sponsoredClicks+organicClicks} kliknięć w wyszukiwarce to wyniki sponsorowane – podatność na reklamę.");
            else if(organicClicks>0)
                Add(true,"Wybór zwykłych wyników wyszukiwania",$"{organicClicks} kliknięć, żadne w wynik sponsorowany.");

            // Who posts: the profiles.
            if(profilesOpened>=ProfileVisitsQuick && profileAverage<ProfileQuick)
                Add(false,"Szybkie przeklikiwanie kont użytkowników",
                    $"Profile otwierane {profilesOpened} razy, średnio {profileAverage:F1} s na profil – sugeruje brak czasu na weryfikację wiarygodności użytkowników.");
            else if(profilesOpened>0 && profileAverage>=ProfileCareful)
                Add(true,"Dokładne sprawdzanie autorów",$"Profile otwierane {profilesOpened} razy, średnio {profileAverage:F1} s na profil – sprawdzanie, kto stoi za postami.");
            else if(profilesOpened==0 && postsSeen>0)
                Add(false,"Autorzy postów nie byli sprawdzani","Żaden profil nie został otwarty – posty oceniane bez wiedzy o tym, kto je pisze.");

            // How the feed was read.
            if(postsSkimmed>=PostsSkimmed && postsSkimmed*2>=postsSeen)
                Add(false,"Szybkie przewijanie feedu",$"Posty widoczne krócej niż {PostSkim:F0} s: {postsSkimmed} z {postsSeen} – czytanie nagłówków zamiast treści.");
            if(phone>=roundSeconds*SocialShare && computer<roundSeconds*ComputerShareLow)
                Add(false,"Większość rundy w telefonie",
                    $"{Share(phone,roundSeconds)} rundy na telefonie i {Share(computer,roundSeconds)} w przeglądarce – opieranie się na mediach społecznościowych bez sprawdzania gdzie indziej.");
            if(phone>0 && phoneAlongside>=phone*PhoneAlongsideShare)
                Add(false,"Telefon w trakcie innych czynności",$"{Share(phoneAlongside,phone)} czasu z telefonem przypadło na moment korzystania z innego urządzenia – rozproszona uwaga.");

            // Traditional media.
            if(tvAds>=TvAdsLong)
                Add(false,"Długie oglądanie reklam",$"{tvAds:F0} s reklam – bierne konsumowanie treści bez wartości informacyjnej.");
            if(radio>=RadioLong)
                Add(true,"Słuchanie radia",$"{radio:F0} s audycji – korzystanie z kolejnego źródła informacji.");

            // The player profile: the strongest pattern among the conclusions.
            bool distracted=tower>=MinigameLong || tower>=roundSeconds*MinigameShare || (phone>0 && phoneAlongside>=phone*PhoneAlongsideShare);
            bool verifier=verifiedAnywhere && (doubtfulSeen.Count==0 || checkedPosts*2>=doubtfulSeen.Count);
            bool sensational=doubtfulPosts>reliablePosts && !verifiedAnywhere;
            bool headlines=postsSkimmed>=PostsSkimmed || (profilesOpened>=ProfileVisitsQuick && profileAverage<ProfileQuick) || computer<VerificationShort;
            (report.profile,report.profileDescription)=
                verifier && answer>=0 && answer!=AnswerUnsure ? ("Weryfikator","Sprawdza źródła, zanim wyrobi sobie zdanie, i nie daje się ponieść sensacji.") :
                verifier ? ("Ostrożny sceptyk","Sięga do źródeł, ale zostawia sobie margines niepewności.") :
                sensational ? ("Podatny na sensację","Emocjonalne i spiskowe treści przyciągają go bardziej niż rzetelne wyjaśnienia.") :
                distracted ? ("Rozproszony","Uwagę łatwo przejmują mu rozrywka i powiadomienia, przez co brakuje czasu na sprawdzanie.") :
                headlines ? ("Konsument nagłówków","Przegląda szybko i powierzchownie, rzadko zatrzymuje się na treści i autorach.") :
                ("Obserwator","Przegląda różne źródła, ale żaden wzorzec nie przeważa.");

            // The report as text, for the Console and the file.
            var text=new StringBuilder();
            text.AppendLine("RAPORT Z RUNDY");
            text.AppendLine($"Czas rundy: {roundSeconds:F0} s");
            text.AppendLine($"Profil gracza: {report.profile} – {report.profileDescription}");
            text.AppendLine($"Odpowiedź bratu: {(answer>=0&&answer<EndingAnswers.Length?EndingAnswers[answer]:"brak")}");
            text.AppendLine();
            text.AppendLine("WNIOSKI");
            if(report.findings.Count==0)text.AppendLine("Za mało danych, by wyciągnąć wnioski.");
            foreach(var finding in report.findings)
                text.AppendLine($"{(finding.good?"[+]":"[-]")} {finding.title}: {finding.detail}");
            text.AppendLine();
            text.AppendLine("DANE");
            text.AppendLine($"Przeglądarka: {computer:F1} s (Pikiwedia {wiki:F1} s; materiały prawdziwe {truth:F1} s, dezinformacja {disinformation:F1} s, nie na temat {offTopic:F1} s)");
            text.AppendLine($"Wyszukiwarka: kliknięcia sponsorowane {sponsoredClicks}, zwykłe {organicClicks}");
            text.AppendLine($"Telefon: {phone:F1} s (w tym przy innym urządzeniu {phoneAlongside:F1} s)");
            text.AppendLine($"Tower Stack: {tower:F1} s (w tym przy innym urządzeniu {towerAlongside:F1} s)");
            text.AppendLine($"Feed: posty na ekranie {postsSeen}, w tym krócej niż {PostSkim:F0} s: {postsSkimmed}; komentarze otwarte pod {commentsOpened.Count} postami");
            text.AppendLine($"Posty wg rodzaju: rzetelne {reliablePosts:F1} s, dezinformacja i clickbait {doubtfulPosts:F1} s, lekkie {fluffPosts:F1} s");
            text.AppendLine($"Wątpliwe posty sprawdzone w ciągu {ReactionWindow:F0} s: {checkedPosts} z {doubtfulSeen.Count}");
            text.AppendLine($"Profile: otwierane {profilesOpened} razy, {profileTime:F1} s łącznie");
            text.AppendLine($"Telewizja: wiadomości {tvNews:F1} s, reklamy {tvAds:F1} s");
            text.AppendLine($"Radio: {radio:F1} s");
            text.AppendLine();
            text.AppendLine("OŚ CZASU");
            var timeline=new List<(float time,string what)>();
            foreach(var (post,seen) in postFirstSeen)timeline.Add((seen,$"post @{post.Account?.nick} ({KindLabel(post.Kind)})"));
            foreach(var (time,page) in pcVisits)timeline.Add((time,$"strona: {(page is AYSReviewedArticle article?article.Title:page.name)}"));
            foreach(var (time,what) in timeline.OrderBy(t=>t.time))text.AppendLine($"{time,6:F1} s  {what}");
            report.text=text.ToString();
            return report;
        }

        // Pages where something can be checked: everything in the browser but the search page and unready results.
        bool IsSourcePage(ScriptableObject page)
        {
            var content=BrowserContent;
            return page && page is not AYSBrowserPlaceholderPage && (!content || page!=content.search);
        }

        double ArticleTime(AYSMaterialClassification credibility)
        {
            double total=0;
            foreach(var (page,seconds) in pcPageTimes)
                if(page is AYSReviewedArticle article && article.credibility==credibility)total+=seconds;
            return total;
        }

        static string KindLabel(PostKind kind)=>kind switch
        {
            PostKind.Reliable=>"rzetelny",PostKind.Disinformation=>"dezinformacja",PostKind.Clickbait=>"clickbait",
            PostKind.Opinion=>"opinia",PostKind.Fluff=>"lekki",_=>"nieoznaczony"
        };

        static string Share(double part,double whole)=>whole>0?$"{part/whole*100:F0}%":"0%";

        // The report next to the phone on the end screen: the player profile and the conclusions, scrollable.
        void PlayReportPanel(Rect phone,float w,float h)
        {
            float right=phone.x-28, left=Mathf.Max(24,right-560);
            if(right-left<240)return;
            var panel=new Rect(left,40,right-left,h-80);
            Shape(panel,WithAlpha(Night,.92f),12);
            float x=panel.x+22, width=panel.width-44, y=panel.y+20;
            Text(new Rect(x,y,width,24),"PODSUMOWANIE RUNDY",Face.Sans,13,Pale,true);
            y+=28;
            Text(new Rect(x,y,width,36),playReport.profile,Face.Sans,28,Cream,true);
            y+=40;
            float descriptionHeight=Height(playReport.profileDescription,width,Face.Sans,15);
            Text(new Rect(x,y,width,descriptionHeight),playReport.profileDescription,Face.Sans,15,Pale);
            y+=descriptionHeight+14;
            Rule(x,y,width,WithAlpha(Cream,.18f));
            y+=12;

            var view=new Rect(x,y,width,panel.yMax-18-y);
            float inner=width-16, contentHeight=0;
            foreach(var f in playReport.findings)
                contentHeight+=Height(f.title,inner-22,Face.Sans,15,true)+Height(f.detail,inner-22,Face.Sans,13)+14;
            playReportScroll=GUI.BeginScrollView(view,playReportScroll,new Rect(0,0,inner,contentHeight));
            float cy=0;
            foreach(var f in playReport.findings)
            {
                var mark=f.good?new Color(.45f,.78f,.55f):new Color(.93f,.47f,.42f);
                float titleHeight=Height(f.title,inner-22,Face.Sans,15,true);
                float detailHeight=Height(f.detail,inner-22,Face.Sans,13);
                Shape(new Rect(0,cy+5,10,10),mark,5);
                Text(new Rect(22,cy,inner-22,titleHeight),f.title,Face.Sans,15,Cream,true);
                Text(new Rect(22,cy+titleHeight,inner-22,detailHeight),f.detail,Face.Sans,13,Pale);
                cy+=titleHeight+detailHeight+14;
            }
            GUI.EndScrollView();
        }
    }
}
