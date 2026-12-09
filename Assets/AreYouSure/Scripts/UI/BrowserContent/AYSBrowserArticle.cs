using System;
using UnityEngine;

namespace AreYouSure
{
    public enum AYSArticleLength { Short, Long }

    public abstract class AYSReviewedArticle : ScriptableObject
    {
        [Tooltip("Ukryta klasyfikacja wiarygodności widoczna po zakończeniu rundy.")]
        public AYSPublicationCredibility credibility;
        [Tooltip("Short wymaga ponad 5 sekund czytania, a Long ponad 10 sekund.")]
        public AYSArticleLength length;
        [TextArea(2, 5)]
        [Tooltip("Streszczenie treści, które pojawi się w podsumowaniu rundy razem z oceną wiarygodności.")]
        public string summary;

        public abstract string Title { get; }
        protected abstract string Introduction { get; }
        public double ReadingThreshold => length == AYSArticleLength.Long ? 10 : 5;

        public string GetSummary()
        {
            string verdict = credibility switch
            {
                AYSPublicationCredibility.Legit => "Wiarygodność — legitny",
                AYSPublicationCredibility.Fake => "Wiarygodność — fake",
                _ => "Wiarygodność — nieoznaczona"
            };
            string description = string.IsNullOrWhiteSpace(summary) ? Introduction : summary;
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
