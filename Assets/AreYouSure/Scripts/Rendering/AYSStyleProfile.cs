using UnityEngine;

namespace AreYouSure
{
    [CreateAssetMenu(menuName = "ARE YOU SURE/Style profile")]
    public sealed class AYSStyleProfile : ScriptableObject
    {
        [Range(0,1)] public float strength = .45f, softness = .18f, contrast = .33f, shadowStrength = .75f;
        [Range(.2f,2)] public float ambient = 1.05f;
        public Color shadowTint = new(.82f,.91f,1f);
        public Color midTint = new(1f,.96f,.91f);
        public Color highlightTint = new(1f,1f,.88f);
        [Range(0,1)] public float dither = .14f, grain = .32f, edge, pixelation;
        [Range(0,1)] public float paletteReduction, ink;
        [Range(1,12)] public float edgeWidth = 5;
    }
}
