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
        [Tooltip("Podpis ikony archiwum na pulpicie i karty archiwum w przeglądarce.")]
        public string archiveButton;
        [Tooltip("Podpis ikony dokumentów na pulpicie.")]
        public string documentsButton;
        [Tooltip("Nazwa aplikacji społecznościowej pod ikoną pulpitu i na jej ekranie.")]
        public string socialButton;
        [Tooltip("Podpis na ekranie testowym aplikacji społecznościowej.")]
        public string socialSubtitle;
        [Tooltip("Tytuł na pasku okna przy przeglądaniu stron.")]
        public string browserTitle;
        [Tooltip("Tytuł na pasku okna po otwarciu widoku dokumentu.")]
        public string documentBrowserTitle;
        [Tooltip("Nazwa karty wyświetlanej, gdy jest na niej otwarta Latarnia. Nowe karty zaczynają od Latarni.")]
        public string searchTab;
        [Tooltip("Nazwa karty po otwarciu artykułu z lokalnego archiwum.")]
        public string articleTab;
        [Tooltip("Nazwa karty po otwarciu dokumentu z pulpitu lub lokalnego archiwum.")]
        public string documentTab;
        [Tooltip("Tytuł zastępczej strony po otwarciu nierozbudowanego wyniku.")]
        public string unavailableTitle;
        [Tooltip("Podpis przycisku powrotu z nierozbudowanej strony do wyników.")]
        public string returnToResults;

        [Header("Adresy w pasku przeglądarki")]
        [Tooltip("Pełny adres indeksu lokalnych materiałów.")]
        public string localIndexAddress;
        [Tooltip("Początek adresu czytnika dokumentów. Gra dopisuje identyfikator dokumentu.")]
        public string documentAddressPrefix;
        [Tooltip("Początek adresu artykułu z archiwum gazety. Gra dopisuje identyfikator materiału.")]
        public string archiveAddressPrefix;
        [Tooltip("Początek adresu pozostałych wiadomości. Gra dopisuje identyfikator materiału.")]
        public string newsAddressPrefix;

        [Header("Lokalny indeks i artykuły")]
        [Tooltip("Główny nagłówek indeksu dostępnego z karty Archiwum.")]
        public string localIndexTitle;
        [Tooltip("Opis widoczny nad listą zachowanych materiałów.")]
        public string localIndexDescription;
        [Tooltip("Etykieta kategorii wyświetlana przy artykułach z archiwum gazety.")]
        public string archivedArticleCategory;
        [Tooltip("Etykieta kategorii komunikatu obserwatorium.")]
        public string observatoryArticleCategory;
        [Tooltip("Etykieta kategorii przy pozostałych lokalnych artykułach.")]
        public string newsArticleCategory;
        [Tooltip("Nagłówek bocznej listy artykułów w archiwalnym wydaniu.")]
        public string archiveRelatedTitle;
        [Tooltip("Nagłówek bocznej listy artykułów w zwykłych wiadomościach.")]
        public string indexRelatedTitle;

        [Header("Czytnik dokumentów")]
        [Tooltip("Etykieta typu dokumentu dla raportu obserwatorium.")]
        public string reportDocumentLabel;
        [Tooltip("Etykieta typu dokumentu dla zwykłej karty materiału.")]
        public string recordDocumentLabel;
        [Tooltip("Napis przy dacie publikacji w czytniku.")]
        public string publicationLabel;
        [Tooltip("Napis przy nazwie autora lub wydawcy w czytniku.")]
        public string originLabel;
        [Tooltip("Nagłówek chronologii w dokumencie obserwatorium.")]
        public string reportTimelineTitle;
        [Tooltip("Podpisy etapów chronologii, wyświetlane od lewej do prawej.")]
        public string[] reportTimelineSteps = Array.Empty<string>();
        [Tooltip("Nagłówek treści właściwej w raporcie obserwatorium.")]
        public string reportBodyTitle;
        [Tooltip("Nagłówek treści w pozostałych dokumentach.")]
        public string documentBodyTitle;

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
        [Tooltip("Znak między nazwą wydawcy lub autora a datą materiału.")]
        public string bylineSeparator;
        [Tooltip("Znak między typem dokumentu a jego identyfikatorem.")]
        public string documentIdSeparator;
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
