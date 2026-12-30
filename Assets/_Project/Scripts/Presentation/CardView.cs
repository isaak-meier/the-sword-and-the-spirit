using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// The cards in the mage's book. The open page shows its spells side by side, the chosen one lifts off the paper, and casting pulls it into her hand, where it burns up.
    /// The faces come from CardFaces.png: see Tools/CardMaker.
    /// </summary>
    class CardView
    {
        const float Wide = 0.100f, Tall = 0.133f; const int Kinds = 10, Across = 4; const float TileU = 512f / 2048f, TileV = 682f / 2048f;
        class Card { public Transform piece; public Vector3 at; public Quaternion turn = Quaternion.identity; public float size; }

        readonly Card[] cards = new Card[Kinds]; readonly Transform book;

        public CardView(ArtSet art, Transform book)
        {
            this.book = book; var paper = new Material(art.prop) { name = "Cards" }; if (art.cardFaces != null) { paper.SetTexture("_FaceTex", art.cardFaces); } paper.SetFloat("_Outline", 0.45f); paper.SetFloat("_Rim", 0.05f);
            for (int i = 0; i < Kinds; i++) { cards[i] = new Card { piece = Convert.Piece("Card", Shape(i), paper, book) }; cards[i].piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cards[i].piece.gameObject.SetActive(false); }
        }

        // Which picture belongs to a spell
        static int Picture(int kind) { return kind < Sim.SPELLS ? 0 : kind - 2; }

        // A stiff card with round corners, a face and a back
        static Mesh Shape(int picture)
        {
            var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var flag = new List<Vector2>(); var tri = new List<int>(); var rim = new List<Vector2>();
            for (int c = 0; c < 4; c++) { float sx = c == 0 || c == 3 ? 1f : -1f, sz = c < 2 ? 1f : -1f; for (int k = 0; k <= 4; k++) { float a = (c * 90f + k * 22.5f) * Mathf.Deg2Rad; rim.Add(new Vector2(sx * (Wide * 0.5f - 0.008f) + Mathf.Cos(a) * 0.008f, sz * (Tall * 0.5f - 0.008f) + Mathf.Sin(a) * 0.008f)); } }
            for (int side = 0; side < 2; side++)
            {
                int tile = side == 0 ? picture : Kinds, first = at.Count; float up = side == 0 ? 1f : -1f; for (int i = -1; i < rim.Count; i++) { Vector2 p = i < 0 ? Vector2.zero : rim[i]; at.Add(new Vector3(p.x, up * 0.0007f, p.y)); normal.Add(Vector3.up * up); float u = p.x / Wide * up + 0.5f, v = p.y / Tall + 0.5f; uv.Add(new Vector2((tile % Across + Mathf.Lerp(0.004f, 0.996f, u)) * TileU, 1f - (tile / Across + 1) * TileV + Mathf.Lerp(0.004f, 0.996f, v) * TileV)); flag.Add(new Vector2(0.4f, 1f)); }
                for (int i = 0; i < rim.Count; i++) { int a = first + 1 + i, b = first + 1 + (i + 1) % rim.Count; if (side == 0) { tri.Add(first); tri.Add(b); tri.Add(a); } else { tri.Add(first); tri.Add(a); tri.Add(b); } }
            }
            var gold = new Color[at.Count]; var shade = new Vector2[at.Count]; for (int i = 0; i < gold.Length; i++) { gold[i] = new Color(0.96f, 0.80f, 0.45f); shade[i] = new Vector2(0.5f, 0.3f); }
            var m = new Mesh { name = "Card" }; m.vertices = at.ToArray(); m.normals = normal.ToArray(); m.colors = gold; m.SetUVs(0, uv.ToArray()); m.SetUVs(1, shade); m.SetUVs(2, flag.ToArray()); m.triangles = tri.ToArray(); return m;
        }

        /// <param name="was">the page she is turning away from</param>
        /// <param name="flip">0 to 1: how far she has got with that</param>
        /// <param name="palm">where the hand is that casts</param>
        public void Draw(Sim sim, GlowSheet glow, int was, float flip, Transform eyes, Vector3 palm, float time, float dt)
        {
            bool on = sim.Magic(); int page = flip < 0.5f ? was : sim.spell; float there = Mathf.SmoothStep(0f, 1f, Mathf.Abs(flip * 2f - 1f)); int chosen = sim.Card(); float quick = 1f - Mathf.Exp(-20f * dt);
            for (int p = 0; p < Sim.Pages.Length; p++)
            {
                int[] kinds = Sim.Pages[p]; for (int i = 0; i < kinds.Length; i++)
                {
                    Card c = cards[Picture(kinds[i])]; bool thrown = kinds[i] == sim.castKind && sim.castT < 0.42f && sim.mageMode, seen = on && (p == page || thrown); if (!seen) { if (c.piece.gameObject.activeSelf) { c.piece.gameObject.SetActive(false); } c.size = 0f; continue; }
                    float fit = kinds.Length > 3 ? 0.80f : 1f, x = (i - (kinds.Length - 1) * 0.5f) * (kinds.Length > 3 ? 0.081f : 0.104f); bool mine = kinds[i] == chosen; bool can = sim.mana >= sim.Cost(kinds[i]);
                    // Its place on the paper: a loose fan, higher in the middle where the spine dips
                    var at = new Vector3(x, 0.056f + 0.0015f * i + 0.24f * Mathf.Abs(x), 0.004f - 0.12f * x * x); Quaternion turn = Quaternion.Euler(-8f, x * 70f, x * 130f); float size = fit * there;
                    if (mine) { at += new Vector3(-x * 0.10f, 0.055f + 0.003f * Mathf.Sin(time * 2.2f), 0.030f); turn = Quaternion.Euler(-16f, x * 30f + 1.5f * Mathf.Sin(time * 1.6f), 0f); size *= 1.42f; } else if (!can) { size *= 0.90f; at.y -= 0.012f; }
                    if (c.piece.gameObject.activeSelf && c.size > 0.01f) { c.at = Vector3.Lerp(c.at, at, quick); c.turn = Quaternion.Slerp(c.turn, turn, quick); c.size = Mathf.Lerp(c.size, size, quick); } else { c.at = at - Vector3.up * 0.03f; c.turn = turn; c.size = 0.02f; }
                    Vector3 place = c.at; Quaternion lie = c.turn; float big = c.size;
                    if (thrown)
                    {
                        // Off the page, across to her hand, and gone in a flash
                        float go = Mathf.SmoothStep(0f, 1f, sim.castT / 0.17f), burn = Mathf.Clamp01((sim.castT - 0.17f) / 0.20f); Vector3 hand = book.InverseTransformPoint(palm + eyes.forward * 0.05f); place = Vector3.Lerp(at, hand, go) + Vector3.up * (0.05f * Mathf.Sin(go * Mathf.PI)); lie = Quaternion.Slerp(turn, Quaternion.Inverse(book.rotation) * eyes.rotation * Quaternion.Euler(-90f + 25f * go, 0f, 0f), go); big = size * (1f - 0.35f * go) * (1f - burn); c.size = 0.02f;
                        Color hot = Tint(p); Vector3 spot = book.TransformPoint(place); glow.Billboard(spot, 0.09f + 0.10f * burn, hot, 0.8f * (1f - burn) * go, Glow.Soft); if (burn > 0f) { glow.Billboard(spot, 0.05f + 0.12f * burn, Color.white, 1f - burn, Glow.Flash, time * 6f); }
                    }
                    if (!c.piece.gameObject.activeSelf) { c.piece.gameObject.SetActive(true); } c.piece.localPosition = place; c.piece.localRotation = lie; c.piece.localScale = Vector3.one * Mathf.Max(0.001f, big);
                    if (mine && !thrown && there > 0.5f) { glow.Flat(book.TransformPoint(place - lie * Vector3.up * 0.006f), book.TransformVector(lie * Vector3.right) * (Wide * 0.80f * big), book.TransformVector(lie * Vector3.forward) * (Tall * 0.78f * big), Tint(p), can ? 0.75f + 0.15f * Mathf.Sin(time * 4f) : 0.2f, Glow.Soft, 0f); }
                }
            }
        }
        static Color Tint(int page) { return page == 0 ? new Color(1f, 0.72f, 0.30f) : page == 1 ? new Color(0.74f, 0.52f, 1f) : new Color(0.40f, 1f, 0.82f); }
    }
}
