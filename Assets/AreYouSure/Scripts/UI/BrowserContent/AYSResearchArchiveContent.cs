using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Archiwum Nauki Doliny", menuName = "ARE YOU SURE/Przeglądarka/Archiwum Nauki Doliny")]
    public sealed class AYSResearchArchiveContent : ScriptableObject
    {
        [Header("Nagłówek i katalog")]
        [Tooltip("Klikalna nazwa serwisu. Kliknięcie prowadzi na początek katalogu.")]
        public string brand;
        [Tooltip("Adres strony głównej Archiwum Nauki Doliny.")]
        public string address;
        [TextArea(2, 5)]
        [Tooltip("Opis katalogu pod paskiem z nazwą Archiwum.")]
        public string introduction;
        [Tooltip("Nazwa pierwszego działu w katalogu oraz kategoria wyświetlana nad tytułem raportu.")]
        public string weatherHeading;
        [Tooltip("Nieaktywne pozycje wyświetlane pod linkiem do raportu meteorologicznego.")]
        public string[] weatherEntries = Array.Empty<string>();
        [Tooltip("Kolejne działy katalogu. Pozycje w tych działach są tekstem informacyjnym.")]
        public AYSResearchArchiveGroup[] catalogSections = Array.Empty<AYSResearchArchiveGroup>();

        [Header("Raport z Meteorologii")]
        [Tooltip("Tytuł artykułu i tekst jedynego linku do raportu w katalogu.")]
        public string reportTitle;
        [Tooltip("Adres raportu widoczny na pasku przeglądarki.")]
        public string reportAddress;
        [Tooltip("Podpis autora lub zespołu widoczny pod tytułem raportu.")]
        public string reportAuthor;
        [Tooltip("Opis rodzaju publikacji i jej daty, wyświetlany pod autorem.")]
        public string reportMetadata;
        [Tooltip("Nagłówki i treść sekcji raportu w kolejności czytania.")]
        public AYSBrowserTextSection[] reportSections = Array.Empty<AYSBrowserTextSection>();
    }

    [Serializable]
    public sealed class AYSResearchArchiveGroup
    {
        [Tooltip("Nagłówek działu katalogu.")]
        public string heading;
        [Tooltip("Tekst pozycji należących do tego działu. Pozycje są wyświetlane z wypunktowaniem.")]
        public string[] entries = Array.Empty<string>();
    }
}
