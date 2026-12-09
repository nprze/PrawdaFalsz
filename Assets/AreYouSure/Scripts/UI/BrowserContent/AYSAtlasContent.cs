using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Atlas Nieba", menuName = "ARE YOU SURE/Przeglądarka/Atlas Nieba")]
    public sealed class AYSAtlasContent : ScriptableObject
    {
        [Tooltip("Nazwa serwisu widoczna w nagłówku i na karcie Przesmyku.")]
        public string brand;
        [Tooltip("Adres strony głównej Atlasa w Latarni i na pasku przeglądarki.")]
        public string address;
        [Tooltip("Artykuły na stronie głównej, czytane od lewej do prawej i od góry do dołu.")]
        public AYSBrowserArticle[] articles = Array.Empty<AYSBrowserArticle>();
    }
}
