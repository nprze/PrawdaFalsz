using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        void RoundHud(float w,float h)
        {
            ReadUiSettings();
            if(game.Station||game.PhoneOpen||game.Paused||game.player.Busy)return;
            Markers(w,h);
            var focus=new Vector2(w*.5f,h*.5f);
            Shape(new Rect(focus.x-1.6f,focus.y-1.6f,3.2f,3.2f),WithAlpha(Cream,.85f),1.6f);
            if(game.player.Hovered)
                WalkPrompt(focus,AYSStation.Label(game.player.Hovered.source),true);
            else if(game.player.HoveredDoor)
                WalkPrompt(focus,game.player.HoveredDoor.Prompt.Replace("[E]","").Trim(),!game.player.HoveredDoor.Locked);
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

    }
}
