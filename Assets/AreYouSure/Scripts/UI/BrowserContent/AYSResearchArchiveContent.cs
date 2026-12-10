using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Instytut Wiedzy w Makowiskach", menuName = "ARE YOU SURE/Przeglądarka/Instytut Wiedzy w Makowiskach")]
    public sealed class AYSResearchArchiveContent : ScriptableObject
    {
        [Header("Nagłówek")]
        [Tooltip("Nazwa serwisu na karcie przeglądarki i w zapasowym nagłówku.")]
        public string brand;
        [Tooltip("Adres strony głównej Instytutu Wiedzy w Makowiskach.")]
        public string address;
        [Tooltip("Tekstura zawierająca symbol wyświetlany obok nazwy na czarnym pasku.")]
        public Texture2D logo;
        [Tooltip("Fragment tekstury zawierający symbol, w znormalizowanych współrzędnych od 0 do 1.")]
        public Rect logoRegion = new(0,0,1,1);
        [Tooltip("Ikona otwierająca wyszukiwanie Instytutu Wiedzy w Makowiskach.")]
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

        [Header("Autorzy artykułów")]
        [Tooltip("Etykieta przed listą nazwisk autorów na stronie artykułu.")]
        public string authorsLabel = "Autorzy:";
        [Tooltip("Nagłówek listy wcześniejszych publikacji na podstronie autora.")]
        public string authorArticlesHeading = "Wcześniejsze artykuły";
        [Tooltip("Etykieta przycisku na podstronie autora, który wraca do poprzednio czytanego artykułu.")]
        public string returnToArticle = "Wróć do artykułu";

        [Header("Starszy raport")]
        [Tooltip("Raport wyświetlany, gdy katalog nie ma skonfigurowanych wyników.")]
        public AYSBrowserArticle fallbackReport;
        [Tooltip("Autorzy starszego raportu i ich wcześniejsze publikacje.")]
        public AYSResearchAuthor[] fallbackAuthors = Array.Empty<AYSResearchAuthor>();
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
        [Tooltip("Autorzy tego artykułu w kolejności wyświetlania. Każde nazwisko prowadzi do podstrony autora.")]
        public AYSResearchAuthor[] authors = Array.Empty<AYSResearchAuthor>();
    }

    [Serializable]
    public sealed class AYSResearchAuthor
    {
        [Tooltip("Imię i nazwisko wyświetlane nad tytułem artykułu.")]
        public string name;
        [Tooltip("Adres podstrony autora widoczny na pasku przeglądarki.")]
        public string address;
        [Tooltip("Tytuły poprzednich publikacji tego autora, wyświetlane bez odnośników.")]
        public string[] previousArticles = Array.Empty<string>();
    }
}
