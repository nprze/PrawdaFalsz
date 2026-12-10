using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Przeglądarka", menuName = "ARE YOU SURE/Przeglądarka/Interfejs i pulpit")]
    public sealed class AYSBrowserContent : ScriptableObject
    {
        [Header("Strony przeglądarki")]
        [Tooltip("Asset z zapytaniem, etykietami i wynikami wyszukiwarki Latarnia.")]
        public AYSBrowserSearchContent search;
        [Tooltip("Asset z katalogiem i artykułami Instytutu Wiedzy w Makowiskach.")]
        public AYSResearchArchiveContent research;
        [Tooltip("Domyślne hasło Pikiwedii dla wyników bez przypisanego artykułu.")]
        public AYSPikiwediaContent wiki;
        [Tooltip("Logo wyświetlane w nagłówku wszystkich haseł Pikiwedii.")]
        public Texture2D wikiLogo;
        [Tooltip("Tło z ikoną używane pod nazwą autora hasła Pikiwedii.")]
        public Texture2D wikiAuthorPlate;
        [Tooltip("Asset z winietą, artykułami i ilustracjami Onatu.")]
        public AYSKronikaContent news;

        [Header("Pulpit i okno przeglądarki")]
        [Tooltip("Tapeta pulpitu komputera wyświetlana również za oknem przeglądarki.")]
        public Texture2D desktopWallpaper;
        [Tooltip("Ikona Googol na pulpicie i na pasku zadań, gdy przeglądarka jest otwarta.")]
        public Texture2D browserIconArtwork;
        [Tooltip("Ikona przycisku Pulpit na pasku zadań.")]
        public Texture2D desktopIconArtwork;
        [Tooltip("Data lub godzina po prawej stronie paska zadań komputera.")]
        public string desktopClock;
        [Tooltip("Podpis przycisku, który wraca z przeglądarki na pulpit.")]
        public string desktopButton;
        [Tooltip("Podpis ikony przeglądarki na pulpicie i jej przycisku na pasku zadań.")]
        public string browserButton;
        [Tooltip("Grafika wspólnego paska adresu i nawigacji, widoczna nad treścią każdej strony w przeglądarce.")]
        public Texture2D toolbarArtwork;
        [Tooltip("Tytuł na pasku okna przy przeglądaniu stron.")]
        public string browserTitle;
        [Tooltip("Nazwa karty wyświetlanej, gdy jest na niej otwarta Latarnia. Nowe karty zaczynają od Latarni.")]
        public string searchTab;
        [Tooltip("Tytuł zastępczej strony po otwarciu nierozbudowanego wyniku.")]
        public string unavailableTitle;
        [Tooltip("Podpis przycisku powrotu z nierozbudowanej strony do wyników.")]
        public string returnToResults;

        [Header("Podpowiedzi nad dolną krawędzią ekranu")]
        [Tooltip("Podpis symbolu lewego przycisku myszy.")]
        public string clickKey;
        [Tooltip("Podpis symbolu kółka myszy.")]
        public string scrollKey;
        [Tooltip("Podpis klawisza Escape w podpowiedziach komputera.")]
        public string backKey;
        [Tooltip("Opis kliknięcia podczas przeglądania wyników wyszukiwania.")]
        public string openResultHint;
        [Tooltip("Opis kliknięcia na pozostałych ekranach komputera.")]
        public string openItemHint;
        [Tooltip("Opis przewijania zawartości komputera.")]
        public string scrollHint;
        [Tooltip("Opis cofania na ekranach, na których jest dostępne.")]
        public string backHint;
        [Tooltip("Opis działania Escape podczas korzystania z przeglądarki.")]
        public string pauseHint;
        [Tooltip("Podpis przycisku wyjścia z komputera przy wyłączonych podpowiedziach.")]
        public string exitLabel;

        [Header("Znaki w treści")]
        [Tooltip("Znak wypunktowania w katalogu i w linkach zewnętrznych Pikiwedii.")]
        public string bullet;

        internal AYSPikiwediaContent WikiArticleFor(AYSBrowserSearchResult result)
        {
            var article = result?.wikiArticle;
            return article ? article : wiki;
        }
    }

    [Serializable]
    public sealed class AYSBrowserTextSection
    {
        [Tooltip("Nagłówek widoczny nad tym fragmentem artykułu.")]
        public string heading;
        [TextArea(3, 10)]
        [Tooltip("Treść tej sekcji. Podziały wierszy są widoczne na stronie.")]
        public string body;
    }
}
