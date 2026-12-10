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
        [Tooltip("Asset z katalogiem Archiwum Nauki Doliny i raportem z działu Meteorologia.")]
        public AYSResearchArchiveContent research;
        [Tooltip("Asset z hasłem Meteorologia, ilustracją i przypisami Pikiwedii.")]
        public AYSPikiwediaContent wiki;
        [Tooltip("Asset z winietą, artykułem i ilustracją Kroniki Doliny.")]
        public AYSKronikaContent news;
        [Tooltip("Asset z kartami i pełnymi tekstami Atlasa Nieba.")]
        public AYSAtlasContent atlas;

        [Header("Pulpit i okno przeglądarki")]
        [Tooltip("Nazwa pulpitu widoczna po prawej stronie ikon aplikacji.")]
        public string desktopTitle;
        [Tooltip("Krótki podpis pod nazwą pulpitu.")]
        public string desktopSubtitle;
        [Tooltip("Godzina wyświetlana na pasku zadań komputera.")]
        public string desktopClock;
        [Tooltip("Podpis przycisku, który wraca z przeglądarki na pulpit.")]
        public string desktopButton;
        [Tooltip("Podpis ikony przeglądarki na pulpicie i jej przycisku na pasku zadań.")]
        public string browserButton;
        [Tooltip("Nazwa aplikacji społecznościowej pod ikoną pulpitu i na jej ekranie.")]
        public string socialButton;
        [Tooltip("Podpis na ekranie testowym aplikacji społecznościowej.")]
        public string socialSubtitle;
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
