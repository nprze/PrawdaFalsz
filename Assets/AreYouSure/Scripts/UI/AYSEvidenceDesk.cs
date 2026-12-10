using System;
using System.Linq;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        static readonly Color DeskPaper=new(.923f,.899f,.818f), DeskRule=new(.27f,.25f,.19f,.32f);
        static readonly Color DeskText=new(.14f,.177f,.171f), DeskGreen=new(.18f,.31f,.29f);
        Vector2 notebookScroll, evidenceScroll;
        string selectedEvidence;

        void RoundHud(float w,float h)
        {
            ReadUiSettings();
            var count=new Rect(22,17,100,35);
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
            else if(showHints&&game.Round.visited.Count<=1)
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
    }
}
