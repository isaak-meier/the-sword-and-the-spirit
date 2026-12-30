using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Every model and material a stage needs, in one asset.</summary>
    [CreateAssetMenu(menuName = "The Sword and The Spirit/Art Set")]
    public class ArtSet : ScriptableObject
    {
        [Header("Fighter")]
        public Mesh torso, head, upperArm, forearm, fist, thigh, shin, boot;
        public Mesh swordRound, swordSlim, swordWinged, swordCrown, swordCross;
        public static readonly string[] SwordNames = { "Round", "Slim", "Winged", "Crown", "Cross" };
        public Mesh Sword(int which) { switch (which) { case 1: return swordRound; case 2: return swordSlim; case 4: return swordCrown; case 5: return swordCross; default: return swordWinged; } } // 1 to 5

        [Header("Arena")]
        public Mesh sandbag, rope, banner, wallTall, wallLow, rubble;
        [Tooltip("One per pillar, clockwise. The first and fifth hold the sandbag's ropes, so keep those tall.")]
        public Mesh[] pillars = new Mesh[8];

        [Header("Mage")]
        public Mesh mage, mageSleeve, mageHand, spellBook, spellPage, spirit;
        public Texture2D spellPages, cardFaces;

        [Header("Materials")]
        public Material character, prop, stone, floor, bannerCloth, sky, effects;

        [Header("Colours")]
        public Color cloth = new Color32(0x2C, 0xCB, 0xC0, 255), clothShade = new Color32(0x1B, 0x84, 0xA0, 255);
        public Color stripe = new Color32(0xFF, 0xFB, 0xF2, 255), stripeShade = new Color32(0xB3, 0xB4, 0xDC, 255);
        public Color slash = new Color32(0x46, 0xDC, 0xD6, 255), spark = new Color32(0xFF, 0xF3, 0xC4, 255);
        [Tooltip("Star, stone, spirit")]
        public Color[] spells = { new Color32(0xFF, 0xD8, 0x6E, 255), new Color32(0xC9, 0x9B, 0xFF, 255), new Color32(0x86, 0xF5, 0xCF, 255) };
        public Color dust = new Color32(0xF4, 0xC9, 0x9C, 255), parry = new Color32(0x9A, 0xF3, 0xFF, 255);
    }
}
