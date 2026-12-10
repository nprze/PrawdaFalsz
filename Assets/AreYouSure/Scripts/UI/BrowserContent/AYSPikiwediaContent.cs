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
        [Tooltip("Podpis autora pod tytułem hasła. Puste pole ukrywa podpis.")]
        public string author;
        [Tooltip("Pogrubiony tytuł pola o weryfikacji informacji. Puste pole ukrywa pole weryfikacji.")]
        public string verificationTitle;
        [TextArea(2, 4)]
        [Tooltip("Dodatkowy opis widoczny pod tytułem zielonego pola.")]
        public string verificationDescription;
        [TextArea(3, 8)]
        [Tooltip("Pierwszy akapit wyświetlany przed sekcjami hasła.")]
        public string introduction;
        [Tooltip("Opcjonalny nagłówek przed pierwszym akapitem hasła.")]
        public string introductionHeading;
        [Tooltip("Nagłówki i treść sekcji hasła w kolejności czytania.")]
        public AYSBrowserTextSection[] sections = Array.Empty<AYSBrowserTextSection>();

        [Header("Ilustracja")]
        [Tooltip("Ilustracja w ramce po prawej stronie hasła.")]
        public Texture2D illustration;
        [Tooltip("Pogrubiony podpis umieszczony bezpośrednio pod ilustracją.")]
        public string illustrationCaption;
        [Tooltip("Informacja o pochodzeniu ilustracji, widoczna pod podpisem.")]
        public string illustrationCredit;
        [Tooltip("Opcjonalna druga ilustracja, wyświetlana przy wybranej sekcji hasła.")]
        public Texture2D additionalIllustration;
        [Tooltip("Podpis pod drugą ilustracją.")]
        public string additionalIllustrationCaption;
        [Min(1)]
        [Tooltip("Numer sekcji, obok której ma się pojawić druga ilustracja. Numeracja zaczyna się od 1.")]
        public int additionalIllustrationSection = 1;

        [Header("Porównanie map temperatur")]
        [Tooltip("Archiwum map, z którego pochodzą obie mapy porównania (te same dane i skale co w Archiwum Onatu). " +
                 "Porównanie pojawia się pod treścią artykułu, jedna mapa pod drugą.")]
        public AYSMapArchive comparisonArchive;
        [Tooltip("Pierwsza (wcześniejsza) mapa: rok i miesiąc z archiwum.")]
        public int comparisonFirstYear = 2003;
        [Range(1, 12)] public int comparisonFirstMonth = 6;
        [Tooltip("Druga (późniejsza) mapa: rok i miesiąc z archiwum.")]
        public int comparisonSecondYear = 2023;
        [Range(1, 12)] public int comparisonSecondMonth = 6;
        [Tooltip("Podpis pod porównaniem.")]
        public string comparisonCaption;

        [Header("Przypisy i linki zewnętrzne")]
        [Tooltip("Nagłówek nad numerowaną listą przypisów.")]
        public string referencesHeading;
        [Tooltip("Nieklikalne pozycje przypisów w kolejności numeracji.")]
        public AYSWikiReference[] references = Array.Empty<AYSWikiReference>();
        [Tooltip("Opcjonalna adnotacja wyświetlana pod przypisami.")]
        public string referencesNote;
        [Tooltip("Znak wyświetlany przed numerem przypisu, na przykład nawias otwierający.")]
        public string referenceNumberPrefix;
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
