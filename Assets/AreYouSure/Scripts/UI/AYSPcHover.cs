using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        const int PcBrandHover = -1;
        readonly Dictionary<int, float> pcHoverAmounts = new();
        PcBrowserTab pcHoverTab;
        PcPage pcHoverPage;
        bool pcPointerInsidePage;

        void BeginPcHover(Rect view)
        {
            if (pcHoverTab != ActivePcTab || pcHoverPage != pcPage)
            {
                pcHoverTab = ActivePcTab;
                pcHoverPage = pcPage;
                pcHoverAmounts.Clear();
            }
            pcPointerInsidePage = view.Contains(Event.current.mousePosition);
        }

        float PcHover(int id, Rect area, float speed = 6f)
        {
            if (Event.current.type != EventType.Repaint) return 0;
            bool hovered = GUI.enabled && pcPointerInsidePage && area.Contains(Event.current.mousePosition);
            if (!pcHoverAmounts.TryGetValue(id, out float amount) && !hovered) return 0;

            amount = Mathf.MoveTowards(amount, hovered ? 1f : 0f, Mathf.Min(Time.unscaledDeltaTime, .05f) * speed);
            if (amount > 0) pcHoverAmounts[id] = amount;
            else pcHoverAmounts.Remove(id);
            // Text styles are cached by color, so keep the number of transition colors bounded.
            return Mathf.Round(Mathf.SmoothStep(0, 1, amount) * 32) / 32;
        }
    }
}
