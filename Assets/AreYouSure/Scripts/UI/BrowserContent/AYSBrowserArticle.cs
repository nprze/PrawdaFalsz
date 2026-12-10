using System;
using UnityEngine;

namespace AreYouSure
{
    public enum AYSArticleLength { Short, Long }

    public enum AYSMaterialClassification
    {
        [InspectorName("Nieoznaczona")] Unclassified = 0,
        [InspectorName("Prawda")] Truth = 1,
        [InspectorName("Dezinformacja")] Disinformation = 2,
        [InspectorName("Nie na temat")] OffTopic = 3
    }

    public abstract class AYSReviewedArticle : ScriptableObject
    {
        [Tooltip("Ocena widoczna w podsumowaniu. Wybierz „Nie na temat” dla materiału niezwiązanego z badaną sprawą.")]
        public AYSMaterialClassification credibility;
        [Tooltip("Short wymaga ponad 5 sekund czytania, a Long ponad 10 sekund.")]
        public AYSArticleLength length;
        [TextArea(2, 5)]
        [Tooltip("Streszczenie treści, które pojawi się w podsumowaniu rundy razem z oceną materiału.")]
        public string summary;

        public abstract string Title { get; }
        protected abstract string Introduction { get; }
        public double ReadingThreshold => length == AYSArticleLength.Long ? 10 : 5;

        public string GetSummary() => FormatSummary(credibility,summary,Introduction);

        internal static string FormatSummary(AYSMaterialClassification credibility,string summary,string introduction)
        {
            string verdict = credibility switch
            {
                AYSMaterialClassification.Truth => "Prawda",
                AYSMaterialClassification.Disinformation => "Dezinformacja",
                AYSMaterialClassification.OffTopic => "Nie na temat",
                _ => "Wiarygodność — nieoznaczona"
            };
            string description = string.IsNullOrWhiteSpace(summary) ? introduction : summary;
            return string.IsNullOrWhiteSpace(description) ? verdict : $"{verdict}\n{description.Trim()}";
        }
    }

    [CreateAssetMenu(fileName = "Artykuł", menuName = "ARE YOU SURE/Przeglądarka/Artykuł")]
    public sealed class AYSBrowserArticle : AYSReviewedArticle
    {
        [Tooltip("Tytuł artykułu na liście oraz na jego stronie.")]
        public string title;
        [Tooltip("Osobny adres artykułu widoczny na pasku przeglądarki.")]
        public string address;
        [TextArea(2, 4)]
        [Tooltip("Krótka zajawka na karcie Atlasa Nieba. Gdy pole jest puste, karta pokazuje pierwszy akapit.")]
        public string preview;
        [TextArea(3, 6)]
        [Tooltip("Pierwszy akapit artykułu, używany również jako zajawka na stronie głównej Onatu.")]
        public string lead;
        [Tooltip("Dalsze akapity i opcjonalne śródtytuły w kolejności czytania.")]
        public AYSBrowserTextSection[] sections = Array.Empty<AYSBrowserTextSection>();

        public override string Title => title;
        protected override string Introduction => lead;
    }
}
