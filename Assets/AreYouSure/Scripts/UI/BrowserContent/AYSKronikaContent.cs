using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Onat", menuName = "ARE YOU SURE/Przeglądarka/Onat")]
    public sealed class AYSKronikaContent : ScriptableObject
    {
        [Header("Winieta i adres")]
        [Tooltip("Nazwa serwisu na karcie Przesmyku i w winiecie, gdy nie przypisano logo.")]
        public string brand;
        [Tooltip("Adres Onatu widoczny w Latarni oraz w pasku strony głównej.")]
        public string address;
        [Tooltip("Logo wyświetlane po lewej stronie winiety.")]
        public Texture2D logo;
        [Tooltip("Hasło wyświetlane w żółtej ramce w winiecie.")]
        public string tagline;
        [Tooltip("Grafika obramowania hasła w winiecie.")]
        public Texture2D taglineFrame;
        [Tooltip("Statyczna ikona lupy w prawym górnym rogu.")]
        public Texture2D searchIcon;
        [Tooltip("Statyczna ikona profilu w prawym górnym rogu.")]
        public Texture2D profileIcon;

        [Header("Strona główna")]
        [Tooltip("Artykuły na stronie głównej w kolejności wyświetlania. Pusta lista otwiera starszy pojedynczy artykuł.")]
        public AYSBrowserArticle[] articles = Array.Empty<AYSBrowserArticle>();

        [Header("Starszy artykuł")]
        [Tooltip("Artykuł otwierany bezpośrednio, gdy lista strony głównej jest pusta.")]
        public AYSBrowserArticle fallbackArticle;
        [Tooltip("Opcjonalna nazwa działu redakcyjnego nad tytułem artykułu.")]
        public string category;
        [Tooltip("Nazwa autora wyświetlana pod tytułem.")]
        public string author;
        [Tooltip("Grafika tła i awatar obok nazwy autora.")]
        public Texture2D authorBackground;
        [Tooltip("Data publikacji pod nazwą autora.")]
        public string publicationDate;
        [Tooltip("Grafika z obrysem oraz ikonami odsłon i polubień.")]
        public Texture2D metricsBackground;
        [Tooltip("Liczba widoczna przy ikonie oka.")]
        public string viewCount;
        [Tooltip("Liczba widoczna przy ikonie kciuka.")]
        public string likeCount;

        [Header("Banery")]
        [Tooltip("Grafika poziomego banera nad tytułem. Brak grafiki ukrywa baner.")]
        public Texture2D topAd;
        [Tooltip("Ramka pod tekstem poziomego banera.")]
        public Texture2D topAdFrame;
        [Tooltip("Napis wyświetlany na poziomym banerze.")]
        public string topAdText;
        [Tooltip("Grafika banera w prawej kolumnie. Brak grafiki ukrywa baner.")]
        public Texture2D sideAd;
        [Tooltip("Ramka pod tekstem banera w prawej kolumnie.")]
        public Texture2D sideAdFrame;
        [TextArea(2, 3)]
        [Tooltip("Napis wyświetlany na banerze w prawej kolumnie.")]
        public string sideAdText;

        [Header("Ilustracja")]
        [Tooltip("Ilustracja umieszczona pod prawym banerem.")]
        public Texture2D illustration;
        [Tooltip("Opcjonalny podpis pod ilustracją.")]
        public string illustrationCaption;
    }
}
