using System;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        AYSDisplaySettings.Display? displayDraft;
        static readonly Color PauseBackdrop = Color32From(36, 36, 35);
        static readonly Color PauseRail = Color32From(45, 40, 51);
        static readonly Color PauseHover = Color32From(61, 55, 69);
        static readonly Color PauseTrack = Color32From(84, 77, 94);
        static readonly Color PausePaper = Color32From(241, 235, 230);
        static readonly Color PauseMuted = Color32From(197, 188, 193);
        static readonly Color PauseControl = Color32From(173, 161, 181);
        const float PauseDisplayControlWidth = 228;
        GUIStyle pauseTrack, pauseThumb;
        Texture2D pauseFade;

        static Rect PauseBounds(float w, float h, float height) =>
            new(Mathf.Clamp(w*.058f, 55, 108), (h-height)*.5f, 352, height);

        void DrawPauseBackdrop(float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            Fill(new Rect(0, 0, w, h), WithAlpha(PauseBackdrop, .21f));
            float edge = PauseBounds(w, h, 0).xMax+16;
            Fill(new Rect(0, 0, edge, h), WithAlpha(PauseBackdrop, .95f));
            if (!pauseFade)
            {
                const int samples = 128;
                pauseFade = new Texture2D(samples, 1, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color[samples];
                for (int i = 0; i < samples; i++)
                    pixels[i] = WithAlpha(Color.white, .95f*(1-Mathf.SmoothStep(0, 1, i/(samples-1f))));
                pauseFade.SetPixels(pixels);
                pauseFade.Apply(false, true);
            }
            var previous = GUI.color;
            GUI.color = AYSAccessibility.ContrastColor(PauseBackdrop);
            GUI.DrawTexture(new Rect(edge, 0, Mathf.Min(250, w-edge), h), pauseFade);
            GUI.color = previous;
        }

        bool PauseAction(Rect area, string label, bool primary = false, bool enabled = true)
        {
            bool hovered = enabled && GUI.enabled && area.Contains(Event.current.mousePosition);
            if (hovered)
                Fill(new Rect(area.x-6, area.y, area.width+12, area.height), PauseRail);
            var ink = !enabled ? WithAlpha(PauseMuted, .53f) : primary || hovered ? PausePaper : PauseMuted;
            Text(area, label, Face.Sans, primary ? 20 : 17, ink, primary, TextAnchor.MiddleLeft);
            return enabled && Hit(area);
        }

        float PauseSlider(Rect area, float value, float min, float max)
        {
            pauseTrack ??= new GUIStyle { fixedHeight = 24 };
            pauseThumb ??= new GUIStyle { fixedWidth = 12, fixedHeight = 16 };
            float next = GUI.HorizontalSlider(area, value, min, max, pauseTrack, pauseThumb);
            float start = area.x+6, end = area.xMax-6, center = area.center.y;
            float knob = Mathf.Lerp(start, end, Mathf.InverseLerp(min, max, next));
            Shape(new Rect(start, center-1.5f, end-start, 3), PauseTrack, 1.5f);
            Shape(new Rect(start, center-1.5f, knob-start, 3), PauseControl, 1.5f);
            Shape(new Rect(knob-5, center-5, 10, 10), GUI.enabled && area.Contains(Event.current.mousePosition) ? PausePaper : PauseControl, 5);
            return next;
        }

        void DrawPauseDisplay(Rect row,AYSDisplaySettings display)
        {
            var actual=AYSDisplaySettings.Actual;
            var draft=displayDraft ?? actual;
            var windowModes=AYSDisplaySettings.Modes;
            int mode=Mathf.Max(0,Array.IndexOf(windowModes,draft.mode));
            mode=DisplayChoice(row,"Tryb okna",AYSDisplaySettings.ModeName(windowModes[mode]),mode,windowModes.Length);
            draft.mode=windowModes[mode];

            var resolutionRow=new Rect(row.x,row.yMax+7,row.width,row.height);
            var resolutions=AYSDisplaySettings.Resolutions(draft.mode,new Vector2Int(draft.width,draft.height));
            int resolution=Array.FindIndex(resolutions,size=>size.x==draft.width && size.y==draft.height);
            if(resolution<0)resolution=resolutions.Length-1;
            var size=resolutions[resolution];
            resolution=DisplayChoice(resolutionRow,"Rozdzielczość",$"{size.x} × {size.y}",resolution,resolutions.Length);
            draft.width=resolutions[resolution].x;
            draft.height=resolutions[resolution].y;

            bool canApply=!display.Pending && !draft.Equals(actual);
            displayDraft=canApply ? draft : null;
            var apply=new Rect(row.x, resolutionRow.yMax+5, row.width, 30);
            if(PauseAction(apply,"Zastosuj zmiany",enabled:canApply))
            {
                display.Trial(draft);
                displayDraft=null;
            }
        }

        int DisplayChoice(Rect row,string label,string value,int index,int count)
        {
            float width=PauseDisplayControlWidth;
            var control=new Rect(row.xMax-width,row.y,width,row.height);
            Text(new Rect(row.x,row.y,row.width-width-10,row.height),label,Face.Sans,16,PausePaper,false,TextAnchor.MiddleLeft);
            Shape(control, PauseRail, 3);
            var valueArea=new Rect(control.x+33,control.y,control.width-66,control.height);
            Text(valueArea,value,Face.Sans,15,PausePaper,false,TextAnchor.MiddleCenter);
            if(count<=1)return index;
            if(Link(new Rect(control.x+2,control.y+2,29,control.height-4),"‹",Face.Sans,20,PauseMuted,PauseHover,false,true))
                return (index+count-1)%count;
            if(Link(new Rect(control.xMax-31,control.y+2,29,control.height-4),"›",Face.Sans,20,PauseMuted,PauseHover,false,true))
                return (index+1)%count;
            return index;
        }

        void DrawDisplayConfirmation(float w,float h,AYSDisplaySettings display)
        {
            var area=PauseBounds(w,h,180);
            Text(new Rect(area.x,area.y+19,area.width,35),"Zachować ustawienia obrazu?",Face.Sans,23,PausePaper);
            string message=display.UsingBorderlessFallback
                ? $"Dostępny jest pełny ekran bez ramek. Powrót za {display.SecondsLeft} s."
                : $"Powrót do poprzedniego trybu za {display.SecondsLeft} s.";
            Text(new Rect(area.x,area.y+62,area.width,42),message,Face.Sans,16,PauseMuted);
            float buttonWidth=(area.width-12)*.5f;
            if(PauseAction(new Rect(area.x,area.y+118,buttonWidth,41),"Zachowaj",primary:true))display.Confirm();
            if(PauseAction(new Rect(area.x+buttonWidth+12,area.y+118,buttonWidth,41),"Cofnij"))display.Revert();
        }
    }
}
