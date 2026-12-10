using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Latarnia", menuName = "ARE YOU SURE/Przeglądarka/Latarnia")]
    public sealed class AYSBrowserSearchContent : ScriptableObject
    {
        [Header("Nagłówek i panel tematu")]
        [Tooltip("Nazwa wyszukiwarki używana w podsumowaniu i wyświetlana, gdy brak grafiki logo.")]
        public string brand;
        [Tooltip("Adres wyszukiwarki widoczny na pasku adresu przeglądarki.")]
        public string address;
        [Tooltip("Zapytanie wyświetlane w polu wyszukiwania.")]
        public string query;
        [Tooltip("Tytuł panelu tematycznego po prawej stronie wyników.")]
        public string topicTitle;
        [TextArea(2, 5)]
        [Tooltip("Opis widoczny w panelu tematycznym po prawej.")]
        public string topicDescription;

        [Header("Grafiki wyszukiwarki")]
        [Tooltip("Logo wyszukiwarki widoczne w lewym górnym rogu.")]
        public Texture2D logoArtwork;
        [Tooltip("Szare tło sekcji wyników sponsorowanych.")]
        public Texture2D sponsoredPanelArtwork;
        [Tooltip("Jasnoniebieskie tło panelu z opisem tematu po prawej.")]
        public Texture2D topicPanelArtwork;
        [Tooltip("Ikona globu wyświetlana przy zwykłych wynikach.")]
        public Texture2D resultIconArtwork;
        [Tooltip("Ikona zakładki wyświetlana przy drugim i kolejnych parzystych wynikach sponsorowanych.")]
        public Texture2D secondarySponsoredIconArtwork;
        [Tooltip("Ikona znacznika wyświetlana przy pierwszym i kolejnych nieparzystych wynikach sponsorowanych.")]
        public Texture2D sponsoredIconArtwork;
        [Tooltip("Ikona globu umieszczona nad tytułem panelu tematycznego.")]
        public Texture2D topicIconArtwork;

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
        [Tooltip("Ikona wyniku używana w karcie przeglądarki i wtedy, gdy brakuje grafiki wyniku.")]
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
