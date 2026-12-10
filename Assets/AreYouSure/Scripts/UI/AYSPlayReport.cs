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
            public string profile, profileDescription, text, towerResult;
            public readonly List<Finding> findings=new();
            // Infographic data (see AYSPlayInfographic).
            public float round;
            public ushort[] activity;
            public string answer;
            public readonly List<(string label,double seconds,Color color)> shares=new(), kinds=new();
            public readonly List<(float time,bool reacted)> doubtful=new();
            public readonly List<(string value,string label,string tip)> numbers=new();
            public readonly List<string> data=new();
            public readonly List<(float time,string what)> timeline=new();
            // The HTML report file, once written.
            public string file;
        }

        PlayReport playReport;

        PlayReport CreatePlayReport(double roundSeconds,int answer)
        {
            var report=BuildPlayReport(roundSeconds,answer);
            Debug.Log(report.text,this);
            try
            {
                var folder=Path.Combine(Application.persistentDataPath,"Raporty");
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,$"raport_{DateTime.Now:yyyyMMdd_HHmmss}");
                File.WriteAllText(file+".html",HtmlReport(report),new UTF8Encoding(false));
                report.file=file+".html";
                Debug.Log($"Raport zapisany: {file}.html",this);
            }
            catch(Exception e)
            {
                Debug.LogWarning($"Nie udało się zapisać raportu: {e.Message}",this);
            }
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
            var doubtfulMarks=new List<(float time,bool reacted)>();
            foreach(var (post,seen) in doubtfulSeen)
            {
                bool reacted=false;
                foreach(var (time,page) in pcVisits)
                {
                    if(time<seen || !IsSourcePage(page))continue;
                    if(time-seen<=ReactionWindow)
                    {
                        reactions.Add(time-seen);
                        reacted=true;
                    }
                    break;
                }
                doubtfulMarks.Add((seen,reacted));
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
            if(pagesOpened>0)sources.Add($"{pagesOpened} {(pagesOpened==1?"strona":pagesOpened%10 is >=2 and <=4 && pagesOpened%100 is <12 or >14?"strony":"stron")} w przeglądarce");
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
                    $"Poza mediami społecznościowymi gracz nie zajrzał do żadnego źródła{(sources.Count>0?$" (przejrzał tylko: {checkedList})":"")}, więc miał za mało informacji, by rozstrzygnąć sprawę. Mimo to odpowiedział zdecydowanie. {answered}.");
            else
                Add(true,"Przyznanie, że brakuje informacji",
                    $"Gracz nie sprawdził źródeł poza mediami społecznościowymi i nie rozstrzygał sprawy na ślepo. {answered}.");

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
                Add(false,"Długi czas spędzony w grach",
                    $"{tower:F0} s w grach ({Share(tower,roundSeconds)} rundy) – bardzo łatwe rozpraszanie się atrakcyjnymi lub zabawnymi treściami.");
            else if(tower>=MinigameNoticed)
                Add(false,"Krótkie ucieczki w gry",$"{tower:F0} s w grach – chwilowe rozproszenie, bez dużego wpływu na resztę rundy.");
            if(towerAlongside>=MinigameAlongside)
                Add(false,"Gry w trakcie innych czynności",
                    $"{towerAlongside:F0} s gry przy otwartym innym urządzeniu – uwaga dzielona między rozrywkę a sprawdzanie informacji.");

            // Verification in trusted sources.
            if(reliableWiki>=WikiLong)
                Add(true,"Długi czas w wiarygodnej encyklopedii internetowej",
                    $"{reliableWiki:F0} s – sugeruje czytanie treści i weryfikację informacji o mapach pogodowych w zaufanym źródle.");
            if(computer<=0)
                Add(false,"Brak weryfikacji w przeglądarce","Komputer nie został użyty – informacje z mediów społecznościowych i tradycyjnych nie były sprawdzane w innych źródłach.");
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
                Add(false,"Szybkie przewijanie mediów społecznościowych",$"Posty widoczne krócej niż {PostSkim:F0} s: {postsSkimmed} z {postsSeen} – czytanie nagłówków zamiast treści.");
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

            FillInfographic(report,roundSeconds,answer,phone,tower,computer,tvNews,tvAds,radio,doubtfulMarks,checkedPosts,pagesOpened,profilesOpened);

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
            if(TowerRoundBest is int best)
            {
                int level=AYSTowerStack.LevelForScore(best);
                report.towerResult=$"Tower Stack · rekord rundy {best} pkt · poziom {level}/{AYSTowerStack.MaxLevel} · " +
                    $"tempo {AYSTowerStack.SpeedMultiplier(level):P0} · szerokość platformy {AYSTowerStack.WidthMultiplier(level):P0} wartości początkowej";
                text.AppendLine(report.towerResult);
            }
            text.AppendLine();
            text.AppendLine("WNIOSKI");
            if(report.findings.Count==0)text.AppendLine("Za mało danych, by wyciągnąć wnioski.");
            foreach(var finding in report.findings)
                text.AppendLine($"{(finding.good?"[+]":"[-]")} {finding.title}: {finding.detail}");
            text.AppendLine();
            text.AppendLine("DANE");
            report.data.Add($"Strony internetowe: {computer:F1} s (encyklopedia internetowa {wiki:F1} s; wiarygodne strony {truth:F1} s, dezinformacyjne strony {disinformation:F1} s, strony nie na temat {offTopic:F1} s)");
            report.data.Add($"Wyszukiwarka: kliknięcia sponsorowane {sponsoredClicks}, zwykłe {organicClicks}");
            report.data.Add($"Telefon: {phone:F1} s (w tym przy innym urządzeniu {phoneAlongside:F1} s)");
            report.data.Add($"Gry: {tower:F1} s (w tym przy innym urządzeniu {towerAlongside:F1} s)");
            report.data.Add($"Media społecznościowe: posty na ekranie {postsSeen}, w tym krócej niż {PostSkim:F0} s: {postsSkimmed}; komentarze otwarte pod {commentsOpened.Count} postami");
            report.data.Add($"Posty wg rodzaju: rzetelne {reliablePosts:F1} s, dezinformacja i clickbait {doubtfulPosts:F1} s, lekkie {fluffPosts:F1} s");
            report.data.Add($"Wątpliwe posty sprawdzone w ciągu {ReactionWindow:F0} s: {checkedPosts} z {doubtfulSeen.Count}");
            report.data.Add($"Profile: otwierane {profilesOpened} razy, {profileTime:F1} s łącznie");
            report.data.Add($"Telewizja: wiadomości {tvNews:F1} s, reklamy {tvAds:F1} s");
            report.data.Add($"Radio: {radio:F1} s");
            foreach(var line in report.data)text.AppendLine(line);
            text.AppendLine();
            text.AppendLine("OŚ CZASU");
            var timeline=report.timeline;
            foreach(var (post,seen) in postFirstSeen)timeline.Add((seen,PostRole(post.Kind)));
            foreach(var (time,page) in pcVisits)timeline.Add((time,PageRole(page)));
            timeline.Sort((a,b)=>a.time.CompareTo(b.time));
            foreach(var (time,what) in timeline)text.AppendLine($"{time,6:F1} s  {what}");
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

        // The report names roles, not the game's own names of sites, accounts or games.
        static string PostRole(PostKind kind)=>kind switch
        {
            PostKind.Reliable=>"wiarygodny post w mediach społecznościowych",
            PostKind.Disinformation=>"dezinformacyjny post w mediach społecznościowych",
            PostKind.Clickbait=>"sensacyjny post (clickbait) w mediach społecznościowych",
            PostKind.Opinion=>"post z opinią w mediach społecznościowych",
            PostKind.Fluff=>"lekki post w mediach społecznościowych",
            _=>"post w mediach społecznościowych"
        };

        string PageRole(ScriptableObject page)
        {
            if(page is AYSReviewedArticle article)
                return article.credibility switch
                {
                    AYSMaterialClassification.Truth=>"wiarygodna strona internetowa",
                    AYSMaterialClassification.Disinformation=>"dezinformacyjna strona internetowa",
                    AYSMaterialClassification.OffTopic=>"strona internetowa nie na temat",
                    _=>"strona internetowa"
                };
            var content=BrowserContent;
            return content && page==content.search?"wyszukiwarka internetowa":"strona internetowa";
        }

        static string Share(double part,double whole)=>whole>0?$"{part/whole*100:F0}%":"0%";

        // The round summary as a standalone HTML page: profile, answer, conclusions, infographic, data and timeline.
        static string HtmlReport(PlayReport r)
        {
            string Esc(string s)=>(s??"").Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;");
            string Hex(Color c)=>"#"+ColorUtility.ToHtmlStringRGB(AYSAccessibility.ContrastColor(c));
            var good=new Color(.45f,.78f,.55f);
            var bad=new Color(.93f,.47f,.42f);
            var html=new StringBuilder();
            html.Append("<!DOCTYPE html>\n<html lang=\"pl\">\n<head>\n<meta charset=\"utf-8\">\n");
            html.Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n");
            html.Append($"<title>Podsumowanie rundy – {Esc(r.profile)}</title>\n<style>\n");
            html.Append($"html{{font-size:{AYSAccessibility.FontSize(16)}px}}\n");
            html.Append($"body{{margin:0;background:{Hex(Night)};color:{Hex(Pale)};font-family:'Segoe UI',Arial,sans-serif;line-height:1.45}}\n");
            html.Append("main{max-width:1000px;margin:0 auto;padding:40px 24px 64px}\n");
            html.Append($"h1{{color:{Hex(Cream)};font-size:2.5rem;margin:4px 0 6px}}\n");
            html.Append($"h2{{color:{Hex(Pale)};font-size:0.875rem;letter-spacing:.08em;text-transform:uppercase;margin:40px 0 14px}}\n");
            html.Append($".kicker{{font-size:0.875rem;font-weight:600;letter-spacing:.08em;color:{Hex(Pale)}}}\n");
            html.Append($".lead{{font-size:1.125rem;margin:0}}\n.answer{{margin-top:14px;padding:12px 16px;border-left:4px solid {Hex(Brass)};background:rgba(255,255,255,.04)}}\n");
            html.Append(".findings{list-style:none;padding:0;margin:0}\n.findings li{display:flex;gap:14px;padding:10px 0;border-bottom:1px solid rgba(255,255,255,.07)}\n");
            html.Append(".dot{flex:none;width:20px;height:20px;border-radius:50%;margin-top:2px;color:#162022;font-weight:700;font-size:1rem;line-height:20px;text-align:center}\n");
            html.Append($".findings b{{color:{Hex(Cream)}}}\n.findings p{{margin:2px 0 0}}\n");
            html.Append("svg{display:block;width:100%;height:auto}\n.tip{cursor:help}\n.tip:hover{stroke:#fff;stroke-width:1.5}\ng.tip:hover{stroke:none}\ng.tip:hover rect{fill-opacity:.06}\n");
            html.Append($"#tip{{position:fixed;display:none;max-width:320px;padding:8px 10px;border-radius:6px;background:{Hex(Cream)};color:{Hex(Night)};font-size:0.8125rem;pointer-events:none;box-shadow:0 4px 14px rgba(0,0,0,.4);z-index:10}}\n");
            html.Append($"details{{margin-top:28px;border-top:1px solid rgba(255,255,255,.1)}}\nsummary{{cursor:pointer;padding:14px 0;color:{Hex(Pale)};font-size:0.875rem;font-weight:600;letter-spacing:.08em;text-transform:uppercase}}\n");
            html.Append(".data{margin:0;padding-left:20px}\n.data li{margin:4px 0}\n");
            html.Append($"table{{border-collapse:collapse;width:100%}}\ntd{{padding:4px 8px;border-bottom:1px solid rgba(255,255,255,.06)}}\ntd:first-child{{color:{Hex(Dim)};white-space:nowrap;width:70px;text-align:right}}\n");
            html.Append("</style>\n</head>\n<body>\n<main>\n");

            html.Append($"<div class=\"kicker\">PODSUMOWANIE RUNDY · {Clock(r.round)}</div>\n");
            html.Append($"<h1>{Esc(r.profile)}</h1>\n<p class=\"lead\">{Esc(r.profileDescription)}</p>\n");
            html.Append($"<div class=\"answer\">Odpowiedź bratu: „{Esc(r.answer)}”</div>\n");
            if(r.towerResult!=null)html.Append($"<p>{Esc(r.towerResult)}</p>\n");

            html.Append("<h2>Wnioski</h2>\n<ul class=\"findings\">\n");
            if(r.findings.Count==0)html.Append("<li>Za mało danych, by wyciągnąć wnioski.</li>\n");
            foreach(var f in r.findings)
                html.Append($"<li><span class=\"dot\" style=\"background:{Hex(f.good?good:bad)}\">{(f.good?"+":"−")}</span><div><b>{Esc(f.title)}</b><p>{Esc(f.detail)}</p></div></li>\n");
            html.Append("</ul>\n");

            html.Append("<h2>Infografika</h2>\n");
            html.Append(InfographicSvg(r));

            html.Append("<details>\n<summary>Dane</summary>\n<ul class=\"data\">\n");
            foreach(var line in r.data)html.Append($"<li>{Esc(line)}</li>\n");
            html.Append("</ul>\n</details>\n");

            html.Append("<details>\n<summary>Oś czasu</summary>\n<table>\n");
            foreach(var (time,what) in r.timeline)html.Append($"<tr><td>{Clock(time)}</td><td>{Esc(what)}</td></tr>\n");
            html.Append("</table>\n</details>\n</main>\n<div id=\"tip\"></div>\n");
            // Explanations of the infographic's colours, shown next to the pointer.
            html.Append("<script>\nconst tip=document.getElementById('tip');\n");
            html.Append("document.addEventListener('mousemove',e=>{const t=e.target.closest('[data-tip]');");
            html.Append("if(!t){tip.style.display='none';return;}tip.textContent=t.dataset.tip;tip.style.display='block';");
            html.Append("const x=Math.min(e.clientX+14,innerWidth-tip.offsetWidth-8),y=e.clientY+18+tip.offsetHeight>innerHeight?e.clientY-tip.offsetHeight-10:e.clientY+18;");
            html.Append("tip.style.left=x+'px';tip.style.top=y+'px';});\n</script>\n</body>\n</html>\n");
            return html.ToString();
        }
    }
}
