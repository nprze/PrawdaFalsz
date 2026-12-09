using System;
using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(fileName = "Kronika Doliny", menuName = "ARE YOU SURE/Przeglądarka/Kronika Doliny")]
    public sealed class AYSKronikaContent : ScriptableObject
    {
        [Header("Winieta i adres")]
        [Tooltip("Nazwa serwisu widoczna po lewej stronie w winiecie.")]
        public string brand;
        [Tooltip("Adres artykułu widoczny w Latarni i na pasku przeglądarki.")]
        public string address;
        [Tooltip("Nazwa działu redakcyjnego nad tytułem artykułu.")]
        public string category;

        [Header("Artykuł")]
        [Tooltip("Duży tytuł wyświetlany na początku artykułu.")]
        public string title;
        [Tooltip("Imię i nazwisko wyświetlane pod tytułem.")]
        public string author;
        [Tooltip("Data i godzina publikacji widoczna obok autora.")]
        public string publicationDate;
        [TextArea(3, 6)]
        [Tooltip("Pogrubiony akapit wprowadzający przed ilustracją.")]
        public string lead;
        [Tooltip("Śródtytuły i akapity artykułu w kolejności czytania.")]
        public AYSBrowserTextSection[] sections = Array.Empty<AYSBrowserTextSection>();

        [Header("Ilustracja")]
        [Tooltip("Główna ilustracja pod akapitem wprowadzającym.")]
        public Texture2D illustration;
        [Tooltip("Podpis opisujący ilustrację i jej pochodzenie.")]
        public string illustrationCaption;
    }
}
