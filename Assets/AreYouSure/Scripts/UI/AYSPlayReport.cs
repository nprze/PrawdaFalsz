using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    // Report written when the round's timer runs out. It reads the times gathered by AYSPcPageTiming and
    // AYSMediaExposure and turns them into conclusions about how the player dealt with information:
    // what distracted them, whether and where they verified, how carefully they looked at who posts.
    // The report goes to the Console and to a text file in Application.persistentDataPath/Raporty.
    public sealed partial class AYSHud
    {
        // Thresholds of the conclusions, in seconds (or a share of the round where named so).
        const double MinigameLong=60, MinigameShare=.2, MinigameNoticed=20, MinigameAlongside=15;
        const double WikiLong=20, VerificationShort=10;
        const double ProfileQuick=3, ProfileCareful=8; const int ProfileVisitsQuick=3;
        const double PostSkim=2; const int PostsSkimmed=5;
        const double SocialShare=.5, ComputerShareLow=.1;
        const double PhoneAlongsideShare=.5, TvNewsWatched=15, TvAdsLong=60, RadioLong=30;

        sealed class Finding
        {
            public string title, detail;
            public bool good;
        }

        internal void CreatePlayReport(double roundSeconds)
        {
            string report=BuildPlayReport(roundSeconds);
            Debug.Log(report,this);
            try
            {
                var folder=Path.Combine(Application.persistentDataPath,"Raporty");
                Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,$"raport_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                File.WriteAllText(file,report,Encoding.UTF8);
                Debug.Log($"Raport zapisany: {file}",this);
            }
            catch(Exception e)
            {
                Debug.LogWarning($"Nie udało się zapisać raportu: {e.Message}",this);
            }
        }

        string BuildPlayReport(double roundSeconds)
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

            var findings=new List<Finding>();
            void Add(bool good,string title,string detail)=>findings.Add(new Finding{good=good,title=title,detail=detail});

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
            if(tvNews>=TvNewsWatched)
                Add(true,"Obejrzane wiadomości pogodowe",$"{tvNews:F0} s wiadomości w telewizji – sięgnięcie do materiału, o którym mówił feed.");
            if(tvAds>=TvAdsLong)
                Add(false,"Długie oglądanie reklam",$"{tvAds:F0} s reklam – bierne konsumowanie treści bez wartości informacyjnej.");
            if(radio>=RadioLong)
                Add(true,"Słuchanie radia",$"{radio:F0} s audycji – korzystanie z kolejnego źródła informacji.");

            // The report itself.
            var text=new StringBuilder();
            text.AppendLine("RAPORT Z RUNDY");
            text.AppendLine($"Czas rundy: {roundSeconds:F0} s");
            text.AppendLine();
            text.AppendLine("WNIOSKI");
            if(findings.Count==0)text.AppendLine("Za mało danych, by wyciągnąć wnioski.");
            foreach(var finding in findings.OrderBy(f=>f.good))
                text.AppendLine($"{(finding.good?"[+]":"[-]")} {finding.title}: {finding.detail}");
            text.AppendLine();
            text.AppendLine("DANE");
            text.AppendLine($"Przeglądarka: {computer:F1} s (Pikiwedia {wiki:F1} s; materiały prawdziwe {truth:F1} s, dezinformacja {disinformation:F1} s, nie na temat {offTopic:F1} s)");
            text.AppendLine($"Telefon: {phone:F1} s (w tym przy innym urządzeniu {phoneAlongside:F1} s)");
            text.AppendLine($"Tower Stack: {tower:F1} s (w tym przy innym urządzeniu {towerAlongside:F1} s)");
            text.AppendLine($"Feed: posty na ekranie {postsSeen}, w tym krócej niż {PostSkim:F0} s: {postsSkimmed}");
            text.AppendLine($"Profile: otwierane {profilesOpened} razy, {profileTime:F1} s łącznie");
            text.AppendLine($"Telewizja: wiadomości {tvNews:F1} s, reklamy {tvAds:F1} s");
            text.AppendLine($"Radio: {radio:F1} s");
            foreach(var (page,seconds) in pcPageTimes.OrderByDescending(p=>p.Value))
                text.AppendLine($"  strona: {(page is AYSReviewedArticle article?article.Title:page.name)} — {seconds:F1} s");
            return text.ToString();
        }

        double ArticleTime(AYSMaterialClassification credibility)
        {
            double total=0;
            foreach(var (page,seconds) in pcPageTimes)
                if(page is AYSReviewedArticle article && article.credibility==credibility)total+=seconds;
            return total;
        }

        static string Share(double part,double whole)=>whole>0?$"{part/whole*100:F0}%":"0%";
    }
}
