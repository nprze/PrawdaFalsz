using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color DeskPaper=new(.923f,.899f,.818f), DeskRule=new(.27f,.25f,.19f,.32f);
        static readonly Color DeskText=new(.14f,.177f,.171f), DeskGreen=new(.18f,.31f,.29f);
        Vector2 notebookScroll, evidenceScroll, reviewScroll, replyScroll;
        string selectedEvidence;
        RoundReport renderedReport;

        void RoundHud(float w,float h)
        {
            ReadUiSettings();
            int seconds=Mathf.CeilToInt(game.Round.Remaining);
            var timer=new Rect(22,17,100,35);
            Shape(timer,WithAlpha(Night,.87f),4);
            Fill(new Rect(timer.x+6,timer.y+5,2,timer.height-10),seconds<30?new Color(.83f,.62f,.35f):WithAlpha(Pale,.53f));
            Text(new Rect(timer.x+12,timer.y,81,timer.height),$"{seconds/60:00}:{seconds%60:00}",Face.Mono,19,Cream,true,TextAnchor.MiddleCenter);
            var count=new Rect(129,17,100,35);
            if(QuietButton(count,game.Round.evidence.Count.ToString(),Icon.Archive,Cream,Petrol))game.ToggleNotebook();
            if(showHints&&!game.Station&&!game.Paused&&!game.Notebook&&count.Contains(Event.current.mousePosition))
                Text(new Rect(count.x+62,24,112,23),"Tab · Materiały",Face.Sans,13,Pale);
            if(game.Station||game.Paused||game.Notebook||game.player.Busy)return;
            Markers(w,h);
            var focus=new Vector2(w*.5f,h*.5f);
            Shape(new Rect(focus.x-1.6f,focus.y-1.6f,3.2f,3.2f),WithAlpha(Cream,.85f),1.6f);
            if(game.player.Hovered)
                WalkPrompt(focus,AYSStation.Label(game.player.Hovered.source),true);
            else if(game.player.HoveredDoor)
                WalkPrompt(focus,game.player.HoveredDoor.Prompt.Replace("[E]","").Trim(),!game.player.HoveredDoor.Locked);
            else if(showHints&&game.Round.visited.Count<=1&&game.Round.Duration-game.Round.Remaining<13)
            {
                var hint=new Rect((w-371)*.5f,h-54,371,29);
                Shape(hint,WithAlpha(Night,.78f),3);
                Text(hint,markerStrength>0?"Podejdź do narzędzia oznaczonego grotem.":"Podejdź do narzędzia i skieruj na nie celownik.",Face.Sans,14,Cream,false,TextAnchor.MiddleCenter);
            }
        }

        void WalkPrompt(Vector2 point,string label,bool active)
        {
            var size=Style(Face.Sans,16,Cream,false,TextAnchor.MiddleLeft,false).CalcSize(new GUIContent(label)).x;
            float width=Mathf.Max(117,size+(showHints&&active?57:29));
            var r=new Rect(point.x-width*.5f,point.y+22,width,34);
            Shape(r,WithAlpha(Night,.90f),4);
            if(showHints&&active)Key(new Rect(r.x+8,r.y+6,25,22),"E",Cream);
            Text(new Rect(r.x+(showHints&&active?42:11),r.y,r.width-18,r.height),label,Face.Sans,16,Cream,true,TextAnchor.MiddleLeft);
        }

        void EvidenceNotice(float w,float h)
        {
            var notice=game.LastEvidenceAction;
            if(string.IsNullOrEmpty(notice))return;
            float time=Time.unscaledTime-game.LastEvidenceAt;
            if(time<0||time>1.8f)return;
            float a=Mathf.Clamp01(time/.12f)*Mathf.Clamp01((1.8f-time)/.30f);
            var r=new Rect(w-251,61,228,40);
            Shape(r,WithAlpha(Night,a*.95f),5);
            Glyph(game.LastEvidenceStored?Icon.Check:Icon.Archive,new Rect(r.x+11,r.y+11,18,18),WithAlpha(Cream,a));
            Text(new Rect(r.x+37,r.y,r.width-39,40),notice,Face.Sans,15,WithAlpha(Cream,a),true,TextAnchor.MiddleLeft);
            if(game.LastEvidencePhoto&&game.LastEvidenceStored&&time<.15f)
            {
                var frame=new Rect(18,18,w-36,h-36);
                Stroke(frame,WithAlpha(Cream,(1-time/.15f)*.16f),2);
            }
        }

        void RoundBriefing(float w,float h)
        {
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.54f));
            var r=Center(w,h,890,550);
            Fill(r,DeskPaper);
            Rule(r.x+26,r.y+26,r.width-52,DeskText);
            Text(new Rect(r.x+29,r.y+39,r.width-58,23),"Informacja do sprawdzenia",Face.System,15,DeskGreen,true);
            Text(new Rect(r.x+27,r.y+71,449,127),game.Round.data.opening.title,Face.Serif,39,DeskText,true);
            Text(new Rect(r.x+30,r.y+207,439,84),game.Round.data.opening.fragments[0].text,Face.Sans,ReaderSize(18),DeskText);
            var photo=new Rect(r.x+495,r.y+56,r.width-522,246);
            if(game.quarry)GUI.DrawTexture(photo,game.quarry,ScaleMode.ScaleAndCrop);
            Text(new Rect(photo.x,photo.yMax+9,photo.width,39),game.Round.data.opening.source,Face.System,14,DeskGreen);
            Rule(r.x+27,r.y+331,r.width-54,DeskRule);
            Text(new Rect(r.x+29,r.y+350,760,40),"Masz "+Mathf.RoundToInt(game.Round.Duration/60)+" minuty na sprawdzenie wiadomości.",Face.Serif,22,DeskText,true);
            Regroup(r.x+29,r.y+400,"E","Użyj narzędzia",DeskText);
            Regroup(r.x+285,r.y+400,"LPM","Zapisz fragment lub kadr",DeskText);
            Regroup(r.x+592,r.y+400,"Tab","Przejrzyj materiały",DeskText);
            var start=new Rect(r.x+28,r.yMax-69,264,40);
            Shape(start,DeskGreen,4);
            if(QuietButton(start,"Rozpocznij sprawdzanie",Icon.Forward,Cream,Petrol))
            {
                game.StartRound();
                game.audioRig?.UiTick();
            }
        }

        void Regroup(float x,float y,string key,string title,Color ink)
        {
            float width=14+key.Length*9;
            Key(new Rect(x,y,width,27),key,ink,true);
            Text(new Rect(x+width+10,y,239,27),title,Face.Sans,15,ink,false,TextAnchor.MiddleLeft);
        }

        void Notebook(float w,float h)
        {
            var r=Center(w,h,Mathf.Min(997,w-86),Mathf.Min(594,h-70));
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.39f));
            Shape(r,DeskPaper,4);
            Text(new Rect(r.x+28,r.y+19,570,48),"Zebrane materiały",Face.Serif,34,DeskText,true);
            Text(new Rect(r.x+29,r.y+75,620,25),game.Round.evidence.Count+" zapisanych",Face.Mono,13,DeskGreen);
            if(QuietButton(new Rect(r.xMax-125,r.y+24,94,34),"Zamknij",Icon.Close,DeskText,new Color(.84f,.82f,.72f)))game.ToggleNotebook();
            Rule(r.x+28,r.y+104,r.width-56,DeskText);
            var list=new Rect(r.x+26,r.y+116,r.width*.348f,r.height-140);
            var body=new Rect(list.xMax+23,list.y,r.xMax-list.xMax-49,list.height);
            Vertical(body.x-13,list.y,list.height,DeskRule);
            var all=game.Round.evidence;
            if(all.Count==0)
            {
                selectedEvidence=null;
                Text(new Rect(body.x+14,body.y+21,body.width-27,50),"Tu pojawią się Twoje materiały",Face.Serif,25,DeskText,true);
                Text(new Rect(body.x+15,body.y+79,body.width-46,70),"Kliknij fragment tekstu albo zapisz zdjęcie lub wypowiedź podczas korzystania z narzędzia.",Face.Sans,ReaderSize(17),DeskGreen);
                return;
            }
            var chosen=all.Find(p=>p.id==selectedEvidence)??all[0];
            selectedEvidence=chosen.id;
            float width=list.width-18,y=0;
            notebookScroll=GUI.BeginScrollView(list,notebookScroll,new Rect(0,0,width,Mathf.Max(list.height-2,all.Count*91)));
            foreach(var item in all)
            {
                var entry=new Rect(1,y,width-1,85);
                if(item.id==selectedEvidence||entry.Contains(Event.current.mousePosition))
                    Fill(entry,item.id==selectedEvidence?new Color(.82f,.83f,.73f):new Color(.87f,.865f,.78f));
                var story=StoryOf(item);
                Glyph(EvidenceIcon(item),new Rect(entry.x+9,entry.y+11,18,18),DeskGreen);
                Text(new Rect(entry.x+37,entry.y+9,entry.width-41,25),TypeOf(item),Face.System,13,DeskGreen,true);
                Text(new Rect(entry.x+9,entry.y+38,entry.width-21,42),story?.title??SourceName(item),Face.Serif,17,DeskText,true);
                if(Hit(entry))
                {
                    selectedEvidence=item.id; evidenceScroll=Vector2.zero;game.audioRig?.UiTick();
                }
                Rule(entry.x,entry.yMax,entry.width,DeskRule);
                y+=91;
            }
            GUI.EndScrollView();
            DrawEvidenceDetail(body,chosen,true);
        }

        Story StoryOf(EvidenceRecord item)=>game.Round.slots.Find(slot=>slot.story==item.materialId&&slot.source.ToString()==item.sourceId)?.content;
        static Source SourceOf(EvidenceRecord e)=>Enum.TryParse<Source>(e.sourceId,out var s)?s:Source.Computer;
        static string SourceName(EvidenceRecord e)=>AYSStation.Label(SourceOf(e));
        static string TypeOf(EvidenceRecord e)=>e.type=="kadr"?"Kadr   /   "+SourceName(e):
            SourceOf(e) switch { Source.TV=>"Program TV",Source.Newspaper=>"Wycinek prasowy",Source.Computer=>"Fragment publikacji",Source.Phone=>"Materiał z telefonu",
                Source.Radio=>"Wypowiedź radiowa",_=>"Rozmowa za oknem" };
        static Icon EvidenceIcon(EvidenceRecord e)=>e.type=="kadr"?Icon.Photo:SourceOf(e) switch
        {Source.TV=>Icon.Tv,Source.Newspaper=>Icon.Paper,Source.Phone=>Icon.Mail,Source.Radio=>Icon.Radio,Source.Window=>Icon.Comments,_=>Icon.Feed};

        void DrawEvidenceDetail(Rect r,EvidenceRecord chosen,bool allowRemoval)
        {
            var story=StoryOf(chosen);
            float viewW=r.width-16, y=8;
            int main=ReaderSize(25),bodyType=ReaderSize(19);
            float titleHeight=Height(story?.title??SourceName(chosen),viewW-26,Face.Serif,main,true);
            float excerpt=Height(chosen.fragment,viewW-40,Face.Serif,bodyType)+37;
            float imageHeight=chosen.type=="kadr"&&game.quarry?Mathf.Min(viewW*.55f,256):0;
            var scroll=new Rect(r.x,r.y,r.width,r.height-(allowRemoval?45:0));
            evidenceScroll=GUI.BeginScrollView(scroll,evidenceScroll,new Rect(0,0,viewW,titleHeight+excerpt+imageHeight+131));
            Text(new Rect(9,y,viewW-18,23),TypeOf(chosen),Face.System,14,DeskGreen,true);y+=29;
            Text(new Rect(9,y,viewW-18,titleHeight),story?.title??SourceName(chosen),Face.Serif,main,DeskText,true);y+=titleHeight+5;
            Text(new Rect(9,y,viewW-18,44),(story?.source??SourceName(chosen))+"   ·   "+story?.date,Face.Sans,14,DeskGreen);y+=48;
            Rule(9,y,viewW-18,DeskRule);y+=15;
            if(imageHeight>0)
            {
                GUI.DrawTexture(new Rect(9,y,viewW-18,imageHeight),game.quarry,ScaleMode.ScaleToFit);
                y+=imageHeight+11;
            }
            var entry=new Rect(9,y,viewW-18,excerpt);
            if(SourceOf(chosen) is Source.Radio or Source.Window)
            {
                Vertical(entry.x,entry.y+3,entry.height-13,new Color(.42f,.53f,.44f));
                Glyph(EvidenceIcon(chosen),new Rect(entry.x+8,entry.y+10,20,20),DeskGreen);
                Text(new Rect(entry.x+34,entry.y+8,entry.width-43,entry.height-13),chosen.fragment,Face.Serif,bodyType,DeskText);
            }
            else
            {
                if(chosen.type!="kadr")Fill(entry,new Color(.958f,.895f,.627f,.68f));
                Text(new Rect(entry.x+9,entry.y+8,entry.width-18,entry.height-13),chosen.fragment,Face.Serif,bodyType,DeskText);
            }
            GUI.EndScrollView();
            if(allowRemoval&&QuietButton(new Rect(r.xMax-146,r.yMax-35,135,31),"Usuń materiał",Icon.Close,DeskText,new Color(.86f,.79f,.70f)))
            {
                game.RemoveEvidence(chosen.id);
                selectedEvidence=null;
                evidenceScroll=Vector2.zero;
            }
        }

        void DecisionMessage(float w,float h)
        {
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.61f));
            var r=Center(w,h,455,650);
            Shape(r,PhoneWhite,17);
            PhoneHeader(r,"Kasia","Wiadomości",Icon.Person);
            Text(new Rect(r.x+15,r.y+139,r.width-30,25),"Dzisiaj · 19:04",Face.System,13,PhoneMuted,false,TextAnchor.MiddleCenter);
            int font=ReaderSize(17);
            float incoming=Height(game.Round.data.sms,r.width-101,Face.System,font)+23;
            var msg=new Rect(r.x+20,r.y+171,r.width-67,incoming);
            Shape(msg,new Color(.88f,.92f,.943f),12);
            Text(new Rect(msg.x+13,msg.y+9,msg.width-26,msg.height-15),game.Round.data.sms,Face.System,font,PhoneInk);
            float y=msg.yMax+20;
            Text(new Rect(r.x+22,y,r.width-44,29),"Wybierz odpowiedź",Face.System,15,PhoneBlue,true);y+=34;
            var view=new Rect(r.x+16,y,r.width-31,r.yMax-y-19);
            float ww=view.width-17, total=0;
            foreach(var response in game.Round.data.responses)total+=Height(response,ww-76,Face.System,font)+32;
            replyScroll=GUI.BeginScrollView(view,replyScroll,new Rect(0,0,ww,Mathf.Max(total,view.height-2)));
            y=0;
            for(int i=0;i<game.Round.data.responses.Length;i++)
            {
                var response=game.Round.data.responses[i];
                float height=Height(response,ww-76,Face.System,font)+22;
                var row=new Rect(20,y,ww-20,height);
                bool hover=row.Contains(Event.current.mousePosition);
                Shape(row,hover?PhoneBlue:new Color(.89f,.925f,.944f),10);
                Text(new Rect(row.x+12,row.y+8,row.width-46,row.height-10),response,Face.System,font,hover?Color.white:PhoneInk);
                Glyph(Icon.Forward,new Rect(row.xMax-22,row.center.y-7,14,14),hover?Cream:PhoneBlue);
                if(Hit(row))game.Answer(i);
                y+=height+10;
            }
            GUI.EndScrollView();
        }

        void DecisionReview(float w,float h)
        {
            var result=game.Round.Result;
            if(result==null)return;
            if(renderedReport!=result){reviewScroll=Vector2.zero;renderedReport=result;}
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.58f));
            var r=Center(w,h,Mathf.Min(w-92,1066),Mathf.Min(h-72,641));
            Fill(r,DeskPaper);
            Text(new Rect(r.x+30,r.y+22,r.width-60,48),"Analiza decyzji",Face.Script,34,DeskText,true);
            string status=result.correct?(result.supported?"Trafna odpowiedź oparta na dowodach":"Trafna odpowiedź przy niepełnych dowodach"):
                result.responsible?"Odpowiedzialne wstrzymanie udostępnienia":"Odpowiedź wymagała weryfikacji";
            Text(new Rect(r.x+31,r.y+80,r.width-62,29),status,Face.System,19,DeskGreen,true);
            Rule(r.x+29,r.y+116,r.width-58,DeskGreen);
            var viewport=new Rect(r.x+26,r.y+129,r.width-52,r.height-189);
            float ww=viewport.width-16,col=(ww-30)*.5f;
            var decision=new List<(string heading,string body,bool emphasized)>
            {
                ("Otrzymana informacja",game.Round.data.opening.title,true),
                ("Twoja odpowiedź",result.response,false),
                ("Technika dezinformacji",result.technique,false)
            };
            if(result.omitted.Length>0)
            {
                var missed=Array.Find(game.Round.data.keyEvidence,s=>Array.Exists(s.fragments,f=>result.omitted.Contains(f.fact)));
                if(missed!=null)decision.Add(("Najważniejszy pominięty materiał",missed.title+" • "+missed.source,false));
            }
            decision.Add(("Na przyszłość",result.recommendation,true));
            var evidence=new List<(string heading,string body,bool emphasized)>
            {
                ("Co się wydarzyło",result.outcome,true),
                ("Weryfikacja i reakcja",result.cause,false)
            };
            foreach(var item in result.evidence)
                evidence.Add((TypeOf(item),item.fragment,false));
            if(result.evidence.Length==0)
                evidence.Add(("Zebrane materiały","W tej rundzie nie zapisano fragmentów.",false));

            var articles=result.readArticles??Array.Empty<ArticleReadingSummary>();
            int reportSize=ReaderSize(17), articleTitleSize=ReaderSize(20), articleBodySize=ReaderSize(16);
            float articleWidth=ww-14, articleTextWidth=articleWidth-32;
            float leftHeight=decision.Sum(item=>43+Height(item.body,col-23,Face.Serif,reportSize,item.emphasized));
            float rightHeight=evidence.Sum(item=>43+Height(item.body,col-23,Face.Serif,reportSize,item.emphasized));
            float articlesStart=3+Mathf.Max(leftHeight,rightHeight)+12;
            float content=articlesStart;
            if(articles.Length>0)
            {
                content+=43;
                foreach(var article in articles)
                    content+=Height(article.title,articleTextWidth,Face.Serif,articleTitleSize,true)
                        +Height(article.summary,articleTextWidth,Face.Sans,articleBodySize)+52;
            }

            reviewScroll=GUI.BeginScrollView(viewport,reviewScroll,new Rect(0,0,ww,Mathf.Max(content,viewport.height)));
            float left=3,right=3;
            foreach(var item in decision)ReviewSection(7,ref left,col,item.heading,item.body,item.emphasized);
            foreach(var item in evidence)ReviewSection(col+29,ref right,col,item.heading,item.body,item.emphasized);
            if(articles.Length>0)
            {
                float y=articlesStart;
                Rule(7,y,articleWidth,DeskGreen);
                Text(new Rect(7,y+9,articleWidth,30),"Przeczytane artykuły",Face.Serif,23,DeskGreen,true);
                y+=43;
                foreach(var article in articles)
                {
                    float titleHeight=Height(article.title,articleTextWidth,Face.Serif,articleTitleSize,true);
                    float bodyHeight=Height(article.summary,articleTextWidth,Face.Sans,articleBodySize);
                    float cardHeight=titleHeight+bodyHeight+42;
                    var card=new Rect(7,y,articleWidth,cardHeight);
                    Shape(card,new Color(.884f,.866f,.783f),4);
                    Text(new Rect(card.x+16,y+10,articleTextWidth,titleHeight),
                        article.title,Face.Serif,articleTitleSize,DeskText,true);
                    Text(new Rect(card.x+16,y+12+titleHeight,articleTextWidth,18),
                        $"Czas czytania — {article.seconds:F2} s",Face.System,13,DeskGreen);
                    Text(new Rect(card.x+16,y+30+titleHeight,articleTextWidth,bodyHeight),
                        article.summary,Face.Sans,articleBodySize,DeskText);
                    y+=cardHeight+10;
                }
            }
            GUI.EndScrollView();
            if(QuietButton(new Rect(r.x+29,r.yMax-47,164,34),"Powtórz próbę",Icon.Forward,DeskText,new Color(.81f,.81f,.71f)))
                game.ResetRound(Environment.TickCount,game.timerSeconds);
            if(articles.Length>0&&QuietButton(new Rect(r.x+205,r.yMax-47,212,34),"Przeczytane artykuły",
                Icon.Feed,DeskText,new Color(.81f,.81f,.71f)))
                reviewScroll.y=articlesStart;
            if(QuietButton(new Rect(r.xMax-136,r.yMax-47,107,34),"Zakończ",Icon.Close,DeskText,new Color(.81f,.81f,.71f)))Application.Quit();
        }

        void ReviewSection(float x,ref float y,float width,string heading,string body,bool emphasized)
        {
            Text(new Rect(x,y,width,23),heading,Face.System,14,DeskGreen,true);y+=25;
            int size=ReaderSize(17);
            float height=Height(body,width-23,Face.Serif,size,emphasized);
            if(emphasized)Fill(new Rect(x-3,y-3,width-4,height+8),new Color(.88f,.846f,.705f,.67f));
            Text(new Rect(x+1,y,width-22,height),body,Face.Serif,size,DeskText,emphasized);
            y+=height+18;
        }
    }
}
