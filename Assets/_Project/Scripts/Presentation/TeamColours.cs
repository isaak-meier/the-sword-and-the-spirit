using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Repaints the fighters for the other side: crimson and black where yours are blue and teal, dark hair where yours is white.</summary>
    public static class TeamColours
    {
        public static ArtSet Enemy(ArtSet art)
        {
            ArtSet other = Object.Instantiate(art); other.name = "Enemy team";
            other.torso = Repaint(art.torso, false); other.head = Repaint(art.head, true); other.upperArm = Repaint(art.upperArm, false); other.forearm = Repaint(art.forearm, false); other.fist = Repaint(art.fist, false);
            other.swordRound = Repaint(art.swordRound, false); other.swordSlim = Repaint(art.swordSlim, false); other.swordWinged = Repaint(art.swordWinged, false); other.swordCrown = Repaint(art.swordCrown, false); other.swordCross = Repaint(art.swordCross, false);
            other.thigh = Repaint(art.thigh, false); other.shin = Repaint(art.shin, false); other.boot = Repaint(art.boot, false); other.mage = Repaint(art.mage, false); other.mageSleeve = Repaint(art.mageSleeve, false);
            other.cloth = new Color32(0xF0, 0x46, 0x4C, 255); other.clothShade = new Color32(0x8E, 0x1E, 0x48, 255);
            other.stripe = new Color32(0x3A, 0x1E, 0x30, 255); other.stripeShade = new Color32(0x20, 0x10, 0x22, 255);
            other.slash = new Color32(0xFF, 0x5A, 0x48, 255); other.parry = new Color32(0xFF, 0xB0, 0x8A, 255);
            other.spells = new Color[] { new Color32(0xFF, 0x5C, 0x7A, 255), new Color32(0xFF, 0x7E, 0x4A, 255), new Color32(0xFF, 0x4E, 0x5E, 255) };
            return other;
        }

        static Mesh Repaint(Mesh source, bool hair)
        {
            Mesh mesh = Object.Instantiate(source); mesh.name = source.name + ", enemy"; Color[] lit = mesh.colors;
            var rg = new System.Collections.Generic.List<Vector2>(); var b = new System.Collections.Generic.List<Vector2>(); mesh.GetUVs(1, rg); mesh.GetUVs(2, b);
            for (int i = 0; i < lit.Length; i++)
            {
                Color shade = Swap(new Color(rg[i].x, rg[i].y, b[i].x), lit[i], hair); lit[i] = Swap(lit[i], lit[i], hair);
                rg[i] = new Vector2(shade.r, shade.g); b[i] = new Vector2(shade.b, b[i].y);
            }
            mesh.colors = lit; mesh.SetUVs(1, rg); mesh.SetUVs(2, b); return mesh;
        }

        // key = the sunlit colour. It decides what a spot is made of, so its shadow always changes with it.
        static Color Swap(Color c, Color key, bool hair)
        {
            float high = Mathf.Max(key.r, Mathf.Max(key.g, key.b)), low = Mathf.Min(key.r, Mathf.Min(key.g, key.b)), light = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            if (hair && low > 0.80f) { return new Color(0.33f, 0.20f, 0.30f) * Mathf.Lerp(0.55f, 1f, (light - 0.8f) * 5f); } // white hair turns dark
            bool cool = key.b > key.r + 0.05f && high - low > 0.10f; if (!cool) { return c; }                      // skin, gold, leather and steel stay as they are
            if (key.g > key.r + 0.25f) { return new Color(0.95f, 0.28f, 0.30f) * (light / 0.80f); }                 // teal turns scarlet
            if (key.r > 0.40f && key.b > 0.6f && key.g < 0.45f) { return new Color(0.80f, 0.17f, 0.27f) * (light / 0.75f); } // her purple robe turns crimson
            return new Color(1f, 0.42f, 0.52f) * (light * 0.82f);                                                      // navy turns dark wine
        }
    }
}
