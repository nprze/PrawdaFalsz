using UnityEngine;

namespace AreYouSure
{
    public enum AYSPublicationCredibility
    {
        [InspectorName("Nieoznaczona")] Unclassified,
        [InspectorName("Legitna")] Legit,
        [InspectorName("Fake")] Fake
    }
}
