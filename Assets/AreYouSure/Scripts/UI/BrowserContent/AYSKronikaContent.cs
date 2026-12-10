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

        [Tooltip("Grafika tła dużej karty na stronie głównej.")]
        public Texture2D homeCardBackground;
        [Tooltip("Ramka pod napisami na reklamach strony głównej.")]
        public Texture2D homePromotionFrame;
        [Tooltip("Napis na poziomych banerach strony głównej.")]
        public string homePromotionText;
        [Tooltip("Sekcje strony głównej, wyświetlane po kolei podczas przewijania.")]
        public AYSOnatHomeSection[] homeSections = Array.Empty<AYSOnatHomeSection>();

        [Header("Warianty stron artykułów")]
        [Tooltip("Opcjonalny zestaw ilustracji, reklam i danych autora przypisany do konkretnego artykułu Onatu.")]
        public AYSOnatArticleDesign[] articleDesigns = Array.Empty<AYSOnatArticleDesign>();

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
        [Tooltip("Ilustracja wyświetlana między wstępem a pierwszym akapitem starszego artykułu.")]
        public Texture2D illustration;
        [Tooltip("Opcjonalny podpis pod ilustracją.")]
        public string illustrationCaption;
        [Tooltip("Zamiast ilustracji: dwie mapy z archiwum map obok siebie, każda z legendą swojej skali. Puste pole pokazuje zwykłą ilustrację.")]
        public AYSMapArchive illustrationArchive;
        public int illustrationFirstYear = 2001;
        [Range(1, 12)] public int illustrationFirstMonth = 7;
        public int illustrationSecondYear = 2025;
        [Range(1, 12)] public int illustrationSecondMonth = 6;

        [Header("Mapy temperatur")]
        [Tooltip("Mapa na stronie Pogoda (prognoza na dziś, 5 grudnia). Puste pole pokazuje szary prostokąt zamiast mapy.")]
        public AYSTemperatureMap weatherMap;
        [Tooltip("Archiwum map pogody: mapa dla każdego miesiąca w Archiwum Onatu. Puste pole wyszarza wszystkie miesiące.")]
        public AYSMapArchive archive;
    }

    [Serializable]
    public sealed class AYSOnatHomeSection
    {
        [Tooltip("Poziomy baner nad kartami tej sekcji.")]
        public Texture2D banner;
        [Tooltip("Pionowa reklama obok kart tej sekcji.")]
        public Texture2D sidePromotion;
        [Tooltip("Napis na pionowej reklamie.")]
        public string sidePromotionText;
        [Tooltip("Duża karta z nagłówkiem.")]
        public AYSOnatHomeCard featured;
        [Tooltip("Pierwsza z dwóch mniejszych kart.")]
        public AYSOnatHomeCard upperTeaser;
        [Tooltip("Druga z dwóch mniejszych kart.")]
        public AYSOnatHomeCard lowerTeaser;
    }

    [Serializable]
    public sealed class AYSOnatHomeCard
    {
        [Tooltip("Zdjęcie pokazane na karcie.")]
        public Texture2D image;
        [TextArea(2, 4)]
        [Tooltip("Nagłówek karty. Puste pole używa tytułu podpiętego artykułu.")]
        public string headline;
        [Tooltip("Pełny artykuł otwierany po kliknięciu karty. Puste pole oznacza statyczną zajawkę.")]
        public AYSBrowserArticle article;
    }

    [Serializable]
    public sealed class AYSOnatArticleDesign
    {
        [Tooltip("Artykuł, do którego stosuje się ten wariant wyglądu.")]
        public AYSBrowserArticle article;
        [Tooltip("Górny baner. Puste pole używa ilustracji domyślnego banera Onatu.")]
        public Texture2D topAd;
        [Tooltip("Obraz reklamy w prawej kolumnie.")]
        public Texture2D sideAd;
        [TextArea(2, 3)]
        [Tooltip("Napis na reklamie w prawej kolumnie.")]
        public string sideAdText;
        [Tooltip("Ilustracja wyświetlana między wstępem a kolejnymi akapitami artykułu.")]
        public Texture2D illustration;
        [Tooltip("Druga ilustracja wewnątrz artykułu, wyświetlana obok pierwszej.")]
        public Texture2D secondIllustration;
        [Tooltip("Podpis autora pod nagłówkiem artykułu.")]
        public string author;
        [Tooltip("Opcjonalna grafika odznaki wyświetlana obok podpisu autora.")]
        public Texture2D authorBadge;
        [Tooltip("Data publikacji wyświetlana pod podpisem autora.")]
        public string publicationDate;
        [Tooltip("Liczba odsłon widoczna przy ikonie oka.")]
        public string viewCount;
        [Tooltip("Liczba polubień widoczna przy ikonie kciuka.")]
        public string likeCount;
    }
}
