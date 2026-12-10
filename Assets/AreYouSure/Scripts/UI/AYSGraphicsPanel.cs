using System;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        AYSDisplaySettings.Display? displayDraft;

        void DrawPauseDisplay(Rect row,AYSDisplaySettings display)
        {
            var actual=AYSDisplaySettings.Actual;
            var draft=displayDraft ?? actual;
            var windowModes=AYSDisplaySettings.Modes;
            int mode=Mathf.Max(0,Array.IndexOf(windowModes,draft.mode));
            mode=DisplayChoice(row,"Tryb okna",AYSDisplaySettings.ModeName(windowModes[mode]),mode,windowModes.Length);
            draft.mode=windowModes[mode];

            var resolutionRow=new Rect(row.x,row.yMax+6,row.width,row.height);
            var resolutions=AYSDisplaySettings.Resolutions(draft.mode,new Vector2Int(draft.width,draft.height));
            int resolution=Array.FindIndex(resolutions,size=>size.x==draft.width && size.y==draft.height);
            if(resolution<0)resolution=resolutions.Length-1;
            var size=resolutions[resolution];
            resolution=DisplayChoice(resolutionRow,"Rozdzielczość",$"{size.x} × {size.y}",resolution,resolutions.Length);
            draft.width=resolutions[resolution].x;
            draft.height=resolutions[resolution].y;

            bool canApply=!display.Pending && !draft.Equals(actual);
            displayDraft=canApply ? draft : null;
            var apply=new Rect(row.x,resolutionRow.yMax+8,row.width,31);
            if(QuietButton(apply,"Zastosuj ustawienia obrazu",Icon.Check,Cream,Petrol,canApply))
            {
                display.Trial(draft);
                displayDraft=null;
            }
        }

        int DisplayChoice(Rect row,string label,string value,int index,int count)
        {
            float width=Mathf.Min(row.width*.56f,231);
            var control=new Rect(row.xMax-width,row.y,width,row.height);
            Text(new Rect(row.x,row.y,row.width-width-10,row.height),label,Face.Sans,15,Pale,false,TextAnchor.MiddleLeft);
            Shape(control,WithAlpha(Petrol,.45f),4);
            var valueArea=new Rect(control.x+32,control.y,control.width-64,control.height);
            Text(valueArea,value,Face.Sans,14,Cream,false,TextAnchor.MiddleCenter);
            if(count<=1)return index;
            if(Link(new Rect(control.x,control.y,32,control.height),"‹",Face.Sans,20,Cream,Petrol,false,true))
                return (index+count-1)%count;
            if(Link(new Rect(control.xMax-32,control.y,32,control.height),"›",Face.Sans,20,Cream,Petrol,false,true))
                return (index+1)%count;
            return index;
        }

        void DrawDisplayConfirmation(float w,float h,AYSDisplaySettings display)
        {
            Fill(new Rect(0,0,w,h),WithAlpha(Night,.34f));
            var area=Center(w,h,420,155);
            Fill(area,Night);
            Stroke(area,Brass);
            Text(new Rect(area.x+19,area.y+16,382,32),"Zachować ustawienia obrazu?",Face.Serif,24,Cream,true);
            string message=display.UsingBorderlessFallback
                ? $"Dostępny jest pełny ekran bez ramek. Powrót za {display.SecondsLeft} s."
                : $"Powrót do poprzedniego trybu za {display.SecondsLeft} s.";
            Text(new Rect(area.x+19,area.y+53,382,47),message,Face.Sans,16,Pale);
            if(Link(new Rect(area.x+19,area.y+106,183,30),"Zachowaj",Face.Sans,16,Cream,Petrol,false,true))display.Confirm();
            if(Link(new Rect(area.x+213,area.y+106,188,30),"Cofnij  ·  Esc",Face.Sans,16,Cream,Petrol,false,true))display.Revert();
        }
    }
}
