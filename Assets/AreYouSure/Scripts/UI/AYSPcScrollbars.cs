using System.Collections.Generic;
using UnityEngine;

namespace AreYouSure
{
    public sealed partial class AYSHud
    {
        enum PcDomain { Latarnia, ArchiwumNaukiDoliny, Pikiwedia, Onat, AtlasNieba }

        GUISkin pcScrollbarSkin;
        readonly Dictionary<PcDomain, GUIStyle> pcScrollbarTracks = new();
        readonly List<Texture2D> pcScrollbarTextures = new();

        Vector2 BeginPcPageScroll(Rect view, Vector2 scroll, Rect content, PcDomain domain)
        {
            var previousSkin = GUI.skin;
            if (!pcScrollbarSkin) CreatePcScrollbarSkin(previousSkin);
            GUI.skin = pcScrollbarSkin;
            try
            {
                return GUI.BeginScrollView(view, scroll, content, GUIStyle.none, pcScrollbarTracks[domain]);
            }
            finally
            {
                GUI.skin = previousSkin;
            }
        }

        void CreatePcScrollbarSkin(GUISkin original)
        {
            pcScrollbarSkin = Instantiate(original);
            pcScrollbarSkin.hideFlags = HideFlags.HideAndDontSave;
            var styles = new List<GUIStyle>();
            AddPcScrollbar(styles, PcDomain.Latarnia, Color32From(27, 38, 53), Color32From(85, 163, 153), 11, 4);
            AddPcScrollbar(styles, PcDomain.ArchiwumNaukiDoliny, Color32From(239, 239, 239), Color32From(108, 108, 108), 12, 0);
            AddPcScrollbar(styles, PcDomain.Pikiwedia, Color32From(229, 235, 239), Color32From(92, 123, 159), 10, 4);
            AddPcScrollbar(styles, PcDomain.Onat, Color32From(249, 230, 215), Color32From(193, 69, 25), 13, 4);
            AddPcScrollbar(styles, PcDomain.AtlasNieba, Color32From(31, 41, 46), Color32From(88, 209, 157), 9, 2);
            pcScrollbarSkin.customStyles = styles.ToArray();
        }

        void AddPcScrollbar(List<GUIStyle> styles, PcDomain domain, Color trackColor, Color thumbColor, int width, int radius)
        {
            string name = domain + "Scrollbar";
            var track = new GUIStyle { name = name, fixedWidth = width, margin = new RectOffset(2, 0, 0, 0) };
            track.normal.background = PcScrollbarTexture(trackColor, 0);

            var thumb = new GUIStyle { name = name + "thumb", border = new RectOffset(radius, radius, radius, radius) };
            thumb.normal.background = PcScrollbarTexture(thumbColor, radius);
            thumb.hover.background = PcScrollbarTexture(Color.Lerp(thumbColor, Color.white, .18f), radius);
            thumb.active.background = thumb.hover.background;

            styles.Add(thumb);
            styles.Add(new GUIStyle { name = name + "upbutton" });
            styles.Add(new GUIStyle { name = name + "downbutton" });
            pcScrollbarTracks.Add(domain, track);
        }

        Texture2D PcScrollbarTexture(Color color, int radius)
        {
            int size = 2 * radius + 1;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - radius, y - radius).magnitude;
                texture.SetPixel(x, y, WithAlpha(color, Mathf.Clamp01(radius + 1f - distance)));
            }

            texture.Apply(false, true);
            pcScrollbarTextures.Add(texture);
            return texture;
        }

        void ReleasePcScrollbarSkin()
        {
            if (pcScrollbarSkin) Destroy(pcScrollbarSkin);
            foreach (var texture in pcScrollbarTextures) Destroy(texture);
        }
    }
}
