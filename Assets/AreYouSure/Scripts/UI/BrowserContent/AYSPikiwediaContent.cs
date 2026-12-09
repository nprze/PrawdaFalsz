using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Pikiwedia", menuName = "ARE YOU SURE/Przeglądarka/Pikiwedia")]
    public sealed class AYSPikiwediaContent : AYSReviewedArticle
    {
        [Header("Nagłówek i artykuł")]
        [Tooltip("Nazwa encyklopedii widoczna obok logo w nagłówku.")]
        public string brand;
        [Tooltip("Adres hasła widoczny na pasku adresu przeglądarki.")]
        public string address;
        [Tooltip("Główny tytuł artykułu.")]
        public string articleTitle;
        [Tooltip("Pogrubiony tytuł zielonego pola o weryfikacji informacji.")]
        public string verificationTitle;
        [TextArea(2, 4)]
        [Tooltip("Dodatkowy opis widoczny pod tytułem zielonego pola.")]
        public string verificationDescription;
        [TextArea(3, 8)]
        [Tooltip("Pierwszy akapit wyświetlany przed sekcjami hasła.")]
        public string introduction;
        [Tooltip("Nagłówki i treść sekcji hasła w kolejności czytania.")]
        public AYSBrowserTextSection[] sections = Array.Empty<AYSBrowserTextSection>();

        [Header("Ilustracja")]
        [Tooltip("Ilustracja w ramce po prawej stronie hasła.")]
        public Texture2D illustration;
        [Tooltip("Pogrubiony podpis umieszczony bezpośrednio pod ilustracją.")]
        public string illustrationCaption;
        [Tooltip("Informacja o pochodzeniu ilustracji, widoczna pod podpisem.")]
        public string illustrationCredit;

        [Header("Przypisy i linki zewnętrzne")]
        [Tooltip("Nagłówek nad numerowaną listą przypisów.")]
        public string referencesHeading;
        [Tooltip("Nieklikalne pozycje przypisów w kolejności numeracji.")]
        public AYSWikiReference[] references = Array.Empty<AYSWikiReference>();
        [Tooltip("Znak wyświetlany po numerze przypisu, na przykład kropka.")]
        public string referenceNumberSuffix;
        [Tooltip("Nagłówek nad wypunktowaną listą odnośników zewnętrznych.")]
        public string externalLinksHeading;
        [Tooltip("Nieklikalne odnośniki wyświetlane pod przypisami.")]
        public AYSWikiReference[] externalLinks = Array.Empty<AYSWikiReference>();
        [Tooltip("Znak dopisywany za nazwą odnośnika, na przykład strzałka w górę i w prawo.")]
        public string linkSuffix;

        public override string Title => articleTitle;
        protected override string Introduction => introduction;
    }

    [Serializable]
    public sealed class AYSWikiReference
    {
        [Tooltip("Niebieski tytuł przypisu lub odnośnika, wyświetlany jako tekst.")]
        public string title;
        [Tooltip("Nazwa źródła widoczna po prawej stronie tytułu.")]
        public string source;
    }
}
