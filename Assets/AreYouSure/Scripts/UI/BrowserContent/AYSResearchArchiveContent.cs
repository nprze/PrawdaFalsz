using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Kroniki Doliny", menuName = "ARE YOU SURE/Przeglądarka/Kroniki Doliny")]
    public sealed class AYSResearchArchiveContent : ScriptableObject
    {
        [Header("Nagłówek")]
        [Tooltip("Nazwa serwisu na karcie przeglądarki i w zapasowym nagłówku.")]
        public string brand;
        [Tooltip("Adres strony głównej Kronik Doliny.")]
        public string address;
        [Tooltip("Białe logo Kronik Doliny wyświetlane na czarnym pasku.")]
        public Texture2D logo;
        [Tooltip("Ikona otwierająca wyszukiwanie Kronik Doliny.")]
        public Texture2D searchIcon;
        [Tooltip("Strzałka wyświetlana obok kategorii wyszukiwania.")]
        public Texture2D categoryIcon;

        [Header("Wyszukiwanie")]
        [Tooltip("Tytuł nad formularzem wyszukiwania.")]
        public string resultsHeading;
        [Tooltip("Zapytanie wypełnione przy pierwszym otwarciu strony. Pokazuje wszystkie przygotowane wyniki.")]
        public string defaultQuery;
        [Tooltip("Nazwa kategorii obejmującej wszystkie wyniki.")]
        public string categoryLabel;
        [Tooltip("Napis na przycisku uruchamiającym wyszukiwanie.")]
        public string searchButton;
        [Tooltip("Komunikat wyświetlany, gdy żaden wynik nie pasuje do zapytania.")]
        public string noResults;
        [Tooltip("Wyniki w kolejności wyświetlania. Wypełnij pole Artykuł w pozycjach, które mają się otwierać.")]
        public AYSResearchResult[] results = Array.Empty<AYSResearchResult>();

        [Header("Starszy raport")]
        [Tooltip("Raport wyświetlany, gdy katalog nie ma skonfigurowanych wyników.")]
        public AYSBrowserArticle fallbackReport;
        [Tooltip("Podpis autora lub zespołu widoczny pod tytułem starszego raportu.")]
        public string reportAuthor;
        [Tooltip("Opis publikacji i data widoczne pod autorem starszego raportu.")]
        public string reportMetadata;
    }

    [Serializable]
    public sealed class AYSResearchResult
    {
        [Tooltip("Tekst widoczny w nawigacji. Jeśli pozycja ma artykuł, ten tekst otwiera publikację.")]
        public string label;
        [Tooltip("Dopisek wyświetlany po tytule wyniku, poza obszarem linku.")]
        public string qualifier;
        [Tooltip("Data widoczna pod tytułem artykułu po otwarciu wyniku.")]
        public string date;
        [Tooltip("Pełny artykuł otwierany po kliknięciu wyniku. Puste pole oznacza nieaktywną pozycję.")]
        public AYSBrowserArticle article;
    }
}
