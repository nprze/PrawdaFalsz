using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace AreYouSure
{
    // Infographic of the round, built from the same data as the play report. During the round every second of play
    // records what the player had on screen (feed, Tower Stack, browser page by credibility, TV, radio). At the end the
    // infographic shows that as a timeline, where the time went, what kind of posts held the attention, and key numbers.
    // It is drawn next to the phone on the end screen (opposite the conclusions) and saved as an SVG next to the report.
    public sealed partial class AYSHud
    {
        [Flags]
        enum Activity : ushort
        {
            Feed=1, Phone=2, Tower=4, PcTruth=8, PcDisinformation=16, PcOther=32, TvNews=64, TvAds=128, Radio=256
        }

        // What the player had on screen in each second of the round.
        readonly ushort[] activityBySecond=new ushort[(int)AYSGame.GameDuration+1];

        static readonly Color InfoFeed=new(.36f,.62f,.93f), InfoPhone=new(.55f,.64f,.74f), InfoTower=new(.96f,.73f,.30f);
        static readonly Color InfoTruth=new(.45f,.78f,.55f), InfoDisinformation=new(.93f,.47f,.42f), InfoNeutral=new(.66f,.69f,.72f);
        static readonly Color InfoTvNews=new(.68f,.55f,.92f), InfoTvAds=new(.92f,.58f,.78f), InfoRadio=new(.35f,.78f,.78f);
        static readonly Color InfoClickbait=new(.96f,.62f,.36f), InfoFluff=new(.86f,.80f,.55f);

        static readonly string[] InfoLanes={"Media społecz.","Gry","Strony www","Telewizja","Radio"};

        void RecordActivity(double seconds)
        {
            if(!game || game.GameOver)return;
            float end=game.RoundTime;
            if(end<=0)return;
            Activity now=0;
            if(shownPosts.Count>0 || shownProfile)now|=Activity.Feed;
            if(shownPhone)now|=Activity.Phone;
            if(shownTower)now|=Activity.Tower;
            if(timedPcPage)
                now|=timedPcPage is AYSReviewedArticle article
                    ? article.credibility switch
                    {
                        AYSMaterialClassification.Truth=>Activity.PcTruth,
                        AYSMaterialClassification.Disinformation=>Activity.PcDisinformation,
                        _=>Activity.PcOther
                    }
                    : Activity.PcOther;
            if(shownFilm.clip)now|=game.television && game.television.IsNews(shownFilm.clip)?Activity.TvNews:Activity.TvAds;
            if(shownRadio.story!=null)now|=Activity.Radio;
            if(now==0)return;
            int last=activityBySecond.Length-1;
            int from=Mathf.Clamp(Mathf.FloorToInt(end-(float)seconds),0,last), to=Mathf.Clamp(Mathf.FloorToInt(end),0,last);
            for(int i=from;i<=to;i++)activityBySecond[i]|=(ushort)now;
        }

        void ResetActivity()=>Array.Clear(activityBySecond,0,activityBySecond.Length);

        static Color? LaneColor(int lane,Activity a)=>lane switch
        {
            0=>(a&Activity.Feed)!=0?InfoFeed:(a&Activity.Phone)!=0&&(a&Activity.Tower)==0?InfoPhone:null,
            1=>(a&Activity.Tower)!=0?InfoTower:null,
            2=>(a&Activity.PcDisinformation)!=0?InfoDisinformation:(a&Activity.PcTruth)!=0?InfoTruth:(a&Activity.PcOther)!=0?InfoNeutral:null,
            3=>(a&Activity.TvNews)!=0?InfoTvNews:(a&Activity.TvAds)!=0?InfoTvAds:null,
            4=>(a&Activity.Radio)!=0?InfoRadio:null,
            _=>null
        };

        // What each colour of the timeline stands for, shown when the pointer is over it.
        static string LaneMeaning(Color color)=>
            color==InfoFeed?"Media społecznościowe – przeglądanie postów i profili autorów":
            color==InfoPhone?"Telefon – inne ekrany (wiadomości, menu, aplikacje)":
            color==InfoTower?"Gra na telefonie":
            color==InfoTruth?"Wiarygodna strona internetowa":
            color==InfoDisinformation?"Dezinformacyjna strona internetowa":
            color==InfoNeutral?"Inna strona internetowa (wyszukiwarka, strona bez oceny lub nie na temat)":
            color==InfoTvNews?"Telewizja – wiadomości":
            color==InfoTvAds?"Telewizja – reklamy":
            color==InfoRadio?"Radio – słuchanie audycji":"";

        // Runs of equal colour in one lane: (first second, seconds long, colour).
        static IEnumerable<(int start,int length,Color color)> LaneRuns(ushort[] activity,int lane,int seconds)
        {
            int start=0;
            Color? current=null;
            for(int i=0;i<=seconds;i++)
            {
                Color? color=i<seconds&&i<activity.Length?LaneColor(lane,(Activity)activity[i]):null;
                if(color==current)continue;
                if(current is Color done)yield return (start,i-start,done);
                current=color;
                start=i;
            }
        }

        // Fills the infographic part of the report.
        void FillInfographic(PlayReport report,double roundSeconds,int answer,
            double phone,double tower,double computer,double tvNews,double tvAds,double radio,
            List<(float time,bool reacted)> doubtful,int checkedPosts,int pagesOpened,int profilesOpened)
        {
            report.round=(float)roundSeconds;
            report.activity=(ushort[])activityBySecond.Clone();
            report.answer=answer>=0&&answer<EndingAnswers.Length?EndingAnswers[answer]:"brak odpowiedzi";
            report.shares.Add(("Media społecznościowe",Math.Max(0,phone-tower),InfoFeed));
            report.shares.Add(("Gry",tower,InfoTower));
            report.shares.Add(("Strony internetowe",computer,InfoTruth));
            report.shares.Add(("TV: wiadomości",tvNews,InfoTvNews));
            report.shares.Add(("TV: reklamy",tvAds,InfoTvAds));
            report.shares.Add(("Radio",radio,InfoRadio));
            double PostTime(PostKind kind)=>postTimes.Where(p=>p.Key.Kind==kind).Sum(p=>p.Value);
            report.kinds.Add(("Rzetelne",PostTime(PostKind.Reliable),InfoTruth));
            report.kinds.Add(("Dezinformacja",PostTime(PostKind.Disinformation),InfoDisinformation));
            report.kinds.Add(("Clickbait",PostTime(PostKind.Clickbait),InfoClickbait));
            report.kinds.Add(("Opinie i pytania",PostTime(PostKind.Opinion),InfoNeutral));
            report.kinds.Add(("Lekkie treści",PostTime(PostKind.Fluff),InfoFluff));
            report.doubtful.AddRange(doubtful);
            report.numbers.Add(($"{checkedPosts}/{doubtful.Count}","wątpliwych postów sprawdzonych w 60 s",
                "Ile z wątpliwych postów (dezinformacja lub clickbait), które gracz zobaczył, zostało sprawdzonych: w ciągu 60 s od pierwszego zobaczenia posta gracz otworzył jakieś źródło w przeglądarce."));
            report.numbers.Add(($"{pagesOpened}","stron otwartych w przeglądarce",
                "Liczba różnych stron internetowych (bez samej wyszukiwarki), które gracz otworzył na komputerze. Każda strona liczona raz, niezależnie od liczby wejść."));
            report.numbers.Add(($"{profilesOpened}","otwarć profili autorów",
                "Ile razy gracz otworzył profil autora posta lub komentarza w mediach społecznościowych, np. żeby sprawdzić, kto stoi za wpisem. Ponowne wejście na ten sam profil liczy się osobno."));
            report.numbers.Add(($"{commentsOpened.Count}","postów z otwartymi komentarzami",
                "Pod iloma różnymi postami gracz rozwinął komentarze, czyli zajrzał do reakcji i sprostowań innych użytkowników."));
            report.numbers.Add(($"{sponsoredClicks}/{sponsoredClicks+organicClicks}","kliknięć w wyniki sponsorowane",
                "Ile ze wszystkich kliknięć w wyniki wyszukiwania trafiło w wyniki sponsorowane (reklamy wyświetlane nad zwykłymi wynikami)."));
            report.numbers.Add(($"{postTimes.Count}","postów, które pojawiły się na ekranie",
                "Liczba różnych postów w mediach społecznościowych, które choć na chwilę były widoczne na ekranie telefonu, także przy szybkim przewijaniu."));
        }

        static string Clock(float seconds)=>$"{(int)seconds/60}:{(int)seconds%60:00}";

        // The infographic as SVG, embedded in the HTML report.
        static string InfographicSvg(PlayReport r)
        {
            var c=CultureInfo.InvariantCulture;
            string F(float v)=>v.ToString("0.#",c);
            string Hex(Color col)=>"#"+ColorUtility.ToHtmlStringRGB(col);
            string Esc(string s)=>s.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;");
            const float W=1000, pad=40, x0=pad+150, bw=W-pad-x0;
            var body=new StringBuilder();
            float y=pad;
            void T(float x,float ty,string s,int size,Color col,bool bold=false,string anchor="start")=>
                body.Append($"<text x=\"{F(x)}\" y=\"{F(ty)}\" font-size=\"{size}\" fill=\"{Hex(col)}\"{(bold?" font-weight=\"bold\"":"")} text-anchor=\"{anchor}\">{Esc(s)}</text>\n");
            // tip: the explanation shown when the pointer is over the shape (see the script in HtmlReport).
            string Tip(string tip)=>tip==null?"":$" class=\"tip\" data-tip=\"{Esc(tip)}\"";
            void R(float x,float ry,float w,float h,Color col,float rx=0,float opacity=1,string tip=null)=>
                body.Append($"<rect x=\"{F(x)}\" y=\"{F(ry)}\" width=\"{F(w)}\" height=\"{F(h)}\" rx=\"{F(rx)}\" fill=\"{Hex(col)}\"{(opacity<1?$" fill-opacity=\"{F(opacity)}\"":"")}{Tip(tip)}/>\n");

            y+=10;

            T(pad,y,"PRZEBIEG RUNDY",14,Pale,true);
            y+=16;
            int seconds=Mathf.Max(1,Mathf.CeilToInt(r.round));
            for(int lane=0;lane<InfoLanes.Length;lane++)
            {
                T(pad,y+12,InfoLanes[lane],13,Pale);
                R(x0,y,bw,16,Cream,0,.06f);
                foreach(var (start,length,color) in LaneRuns(r.activity,lane,seconds))
                    R(x0+bw*start/seconds,y,Mathf.Max(1,bw*length/seconds),16,color,0,1,
                        $"{LaneMeaning(color)}: {Clock(start)}–{Clock(start+length)} ({length} s)");
                y+=26;
            }
            T(pad,y+12,"Wątpliwe posty",13,Pale);
            R(x0,y+8,bw,1,Cream,0,.15f);
            foreach(var (time,reacted) in r.doubtful)
                body.Append($"<circle cx=\"{F(x0+bw*time/seconds)}\" cy=\"{F(y+8)}\" r=\"5\" fill=\"{Hex(reacted?InfoTruth:InfoDisinformation)}\""+
                    Tip($"Wątpliwy post (dezinformacja lub clickbait) zobaczony o {Clock(time)} – "+
                        (reacted?"w ciągu 60 s gracz otworzył źródło, by go sprawdzić":"w ciągu 60 s gracz nie sprawdził go w żadnym źródle"))+"/>\n");
            y+=26;
            for(int minute=0;minute*60<=seconds;minute++)
            {
                float x=x0+bw*minute*60/seconds;
                R(x,y-4,1,6,Cream,0,.3f);
                T(x,y+14,$"{minute}:00",12,Dim,false,"middle");
            }
            y+=36;
            T(pad,y,"Strony www: zielony – wiarygodne, czerwony – dezinformacyjne, szary – inne. Kropki: zielona – post sprawdzony w ciągu 60 s, czerwona – bez sprawdzenia.",12,Dim);
            y+=40;

            T(pad,y,"GDZIE PŁYNĄŁ CZAS",14,Pale,true);
            y+=14;
            double total=r.shares.Sum(s=>s.seconds);
            float bx=pad;
            string ShareTip(string label,double secs)=>
                $"{label}: {secs:F0} s, {(total>0?secs/total*100:0):F0}% czasu, w którym gracz z czegoś korzystał";
            foreach(var (label,secs,color) in r.shares)
            {
                if(total<=0)break;
                float part=(float)((W-2*pad)*secs/total);
                if(part>0)R(bx,y,part,22,color,0,1,ShareTip(label,secs));
                bx+=part;
            }
            if(total<=0)R(pad,y,W-2*pad,22,Cream,0,.06f);
            y+=40;
            float col3=(W-2*pad)/3;
            for(int i=0;i<r.shares.Count;i++)
            {
                var (label,secs,color)=r.shares[i];
                float cx=pad+i%3*col3, cy=y+i/3*24;
                R(cx,cy-10,12,12,color,2,1,ShareTip(label,secs));
                T(cx+18,cy,$"{label}: {secs:F0} s{(total>0?$" ({secs/total*100:F0}%)":"")}",13,Pale);
            }
            y+=(r.shares.Count+2)/3*24+26;

            T(pad,y,"CZAS NA POSTACH WG RODZAJU",14,Pale,true);
            y+=16;
            double most=Math.Max(1,r.kinds.Max(k=>k.seconds));
            foreach(var (label,secs,color) in r.kinds)
            {
                T(pad,y+12,label,13,Pale);
                R(x0,y,bw-60,16,Cream,0,.06f);
                float length=(float)((bw-60)*secs/most);
                if(length>0)R(x0,y,length,16,color,0,1,$"Posty: {label.ToLowerInvariant()} – łącznie {secs:F0} s na ekranie telefonu");
                T(x0+length+8,y+13,$"{secs:F0} s",12,Dim);
                y+=26;
            }
            y+=24;

            T(pad,y,"W LICZBACH",14,Pale,true);
            y+=36;
            for(int i=0;i<r.numbers.Count;i++)
            {
                var (value,label,tip)=r.numbers[i];
                float cx=pad+i%3*col3, cy=y+i/3*64;
                // A transparent area over the number and its label carries the explanation.
                body.Append($"<g{Tip(tip)}><rect x=\"{F(cx-6)}\" y=\"{F(cy-30)}\" width=\"{F(col3-12)}\" height=\"60\" rx=\"6\" fill=\"#fff\" fill-opacity=\"0\"/>\n");
                T(cx,cy,value,28,Cream,true);
                T(cx,cy+22,label,12,Pale);
                body.Append("</g>\n");
            }
            y+=(r.numbers.Count+2)/3*64-24;

            y+=pad-10;

            var svg=new StringBuilder();
            svg.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(W)}\" height=\"{F(y)}\" viewBox=\"0 0 {F(W)} {F(y)}\" font-family=\"Segoe UI, Arial, sans-serif\">\n");
            svg.Append($"<rect width=\"100%\" height=\"100%\" fill=\"{Hex(Night)}\"/>\n");
            svg.Append(body);
            svg.Append("</svg>\n");
            return svg.ToString();
        }
    }
}
