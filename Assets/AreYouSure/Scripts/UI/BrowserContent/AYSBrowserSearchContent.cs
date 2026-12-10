using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Latarnia", menuName = "ARE YOU SURE/Przeglądarka/Latarnia")]
    public sealed class AYSBrowserSearchContent : ScriptableObject
    {
        [Header("Nagłówek i panel tematu")]
        [Tooltip("Nazwa wyszukiwarki widoczna obok jej ikony.")]
        public string brand;
        [Tooltip("Adres Latarni widoczny na pasku adresu przeglądarki.")]
        public string address;
        [Tooltip("Zapytanie wyświetlane w polu wyszukiwania.")]
        public string query;
        [Tooltip("Tytuł panelu tematycznego po prawej stronie wyników.")]
        public string topicTitle;
        [TextArea(2, 5)]
        [Tooltip("Opis widoczny w panelu tematycznym po prawej.")]
        public string topicDescription;

        [Header("Wyniki")]
        [Tooltip("Nagłówek umieszczony nad sponsorowanymi wynikami.")]
        public string sponsoredHeading;
        [Tooltip("Wyniki sponsorowane w kolejności wyświetlania. Pusta lista ukrywa sekcję.")]
        public AYSBrowserSearchResult[] sponsoredResults = Array.Empty<AYSBrowserSearchResult>();
        [Tooltip("Nagłówek umieszczony nad zwykłymi wynikami.")]
        public string resultsHeading;
        [Tooltip("Zwykłe wyniki w kolejności wyświetlania, pod sekcją sponsorowaną.")]
        public AYSBrowserSearchResult[] results = Array.Empty<AYSBrowserSearchResult>();

        public int Count => sponsoredResults.Length+results.Length;

        public AYSBrowserSearchResult GetResult(int index) =>
            index<sponsoredResults.Length?sponsoredResults[index]:results[index-sponsoredResults.Length];
    }

    [Serializable]
    public sealed class AYSBrowserSearchResult
    {
        [Tooltip("Nazwa serwisu widoczna nad tytułem wyniku.")]
        public string site;
        [Tooltip("Klikalny tytuł wyniku. Pojawia się też na stronie zastępczej.")]
        public string title;
        [TextArea(2, 4)]
        [Tooltip("Krótki opis wyświetlany pod tytułem.")]
        public string description;
        [Tooltip("Wybiera stronę po kliknięciu tytułu, niezależnie od zapisanego adresu.")]
        public AYSBrowserSearchDestination destination;
        [Tooltip("Adres strony otwieranej z tego wyniku. Pikiwedia, IWM i Onat pobierają adresy z własnych assetów.")]
        public string address;
        [Tooltip("Grafika strony wyświetlanej po kliknięciu wyniku zastępczego. Puste pole wyświetla komunikat o braku strony.")]
        public Texture2D pageArtwork;
        [Tooltip("Hasło otwierane przez wynik typu Pikiwedia. Puste pole wybiera domyślne hasło przeglądarki.")]
        public AYSPikiwediaContent wikiArticle;
        [SerializeField]
        [Tooltip("Ikona wyniku widoczna obok nazwy serwisu.")]
        internal AYSHud.Icon icon;
    }

    public enum AYSBrowserSearchDestination
    {
        [InspectorName("Strona w przygotowaniu")] Placeholder,
        [InspectorName("Instytut Wiedzy w Makowiskach")] ResearchArchive,
        [InspectorName("Pikiwedia")] Pikiwedia,
        [InspectorName("Onat")] LocalNews
    }
}
