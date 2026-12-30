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
        const float Wide = 0.100f, Tall = 0.133f; const int Kinds = 12, Across = 5; const float TileU = 1f / 5f, TileV = 1f / 4f; // room for 19 cards and their back
        class Card { public Transform piece; public Vector3 at; public Quaternion turn = Quaternion.identity; public float size; }

        readonly Card[] cards = new Card[Kinds], row = new Card[Sim.CHAIN]; readonly Mesh[] faces = new Mesh[Kinds]; readonly Card flyer; readonly Transform book; int inRow, left; float flyT = 9f; bool met;

        public CardView(ArtSet art, Transform book)
        {
            this.book = book; var paper = new Material(art.prop) { name = "Cards" }; if (art.cardFaces != null) { paper.SetTexture("_FaceTex", art.cardFaces); } paper.SetFloat("_Outline", 0.45f); paper.SetFloat("_Rim", 0.05f);
            for (int i = 0; i < Kinds; i++) { faces[i] = Shape(i); cards[i] = Make(faces[i], paper, book); } for (int i = 0; i < row.Length; i++) { row[i] = Make(faces[0], paper, book.parent); } flyer = Make(faces[0], paper, book.parent);
        }

        static Card Make(Mesh face, Material paper, Transform parent)
        {
            var c = new Card { piece = Convert.Piece("Card", face, paper, parent) }; c.piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.piece.gameObject.SetActive(false); return c;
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
            bool on = sim.Magic(); int page = flip < 0.5f ? was : sim.spell; float there = Mathf.SmoothStep(0f, 1f, Mathf.Abs(flip * 2f - 1f)); int chosen = sim.Chosen(); float quick = 1f - Mathf.Exp(-20f * dt);
            for (int p = 0; p < Sim.Pages.Length; p++)
            {
                int[] kinds = Sim.Pages[p]; for (int i = 0; i < kinds.Length; i++)
                {
                    Card c = cards[Picture(kinds[i])]; bool thrown = kinds[i] == sim.castKind && sim.castT < 0.42f && !sim.fromChain, seen = on && (p == page || thrown); if (!seen) { if (c.piece.gameObject.activeSelf) { c.piece.gameObject.SetActive(false); } c.size = 0f; continue; }
                    // Up to four lie in one row. More take two, the first row further up the page
                    int rows = kinds.Length > 4 ? 2 : 1, wide = (kinds.Length + rows - 1) / rows, line = i / wide, there_ = Mathf.Min(wide, kinds.Length - line * wide); float gap = Mathf.Min(0.104f, 0.324f / wide), fit = rows > 1 ? Mathf.Min(0.70f, gap / 0.104f) : wide > 3 ? 0.80f : 1f, x = (i - line * wide - (there_ - 1) * 0.5f) * gap, down = rows > 1 ? (line - 0.5f) * 0.098f : 0f; bool mine = kinds[i] == chosen; bool can = sim.mana >= sim.Cost(kinds[i]);
                    // Its place on the paper: a loose fan, higher in the middle where the spine dips
                    var at = new Vector3(x, 0.056f + 0.0015f * i + 0.24f * Mathf.Abs(x) + (rows > 1 ? 0.012f * (1 - line) : 0f), 0.004f - 0.12f * x * x - down); Quaternion turn = Quaternion.Euler(-8f, x * 70f, x * 130f); float size = fit * there;
                    if (mine) { at += new Vector3(-x * 0.10f, 0.055f + 0.003f * Mathf.Sin(time * 2.2f), 0.030f); turn = Quaternion.Euler(-16f, x * 30f + 1.5f * Mathf.Sin(time * 1.6f), 0f); size *= rows == 1 ? 1.42f : line == 0 ? 1.75f : 1.55f; if (rows > 1) { at.y += 0.022f; at.z += line * 0.02f; } } else if (!can) { size *= 0.90f; at.y -= 0.012f; }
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

        // ---- The chain ----
        // Cards that are out of the book already hang in the air in front of her, the next one closest to the hand that casts
        static Vector3 Slot(int i) { float k = i == 0 ? 0f : 0.022f + 0.034f * i; return new Vector3(0.110f - k * 0.86f, -0.132f + 0.026f * Mathf.Sin(Mathf.Clamp01(k / 0.30f) * Mathf.PI), 0.43f + 0.004f * i); }

        public void DrawChain(Sim sim, GlowSheet glow, Transform eyes, Vector3 sway, Vector3 palm, float time, float dt)
        {
            if (!met) { met = true; left = sim.chainCast; inRow = 0; } float quick = 1f - Mathf.Exp(-22f * dt); int count = sim.Magic() ? sim.chainCount : 0;
            for (; left < sim.chainCast; left++) // one has gone: it flies, and the others move up
            {
                if (inRow == 0) { continue; } flyer.at = row[0].at; flyer.turn = row[0].turn; flyer.size = row[0].size; flyT = 0f; for (int i = 1; i < inRow; i++) { row[i - 1].at = row[i].at; row[i - 1].turn = row[i].turn; row[i - 1].size = row[i].size; } inRow--;
            }
            float purse = sim.mana;
            for (int i = 0; i < row.Length; i++)
            {
                Card c = row[i]; bool on = i < count; if (c.piece.gameObject.activeSelf != on) { c.piece.gameObject.SetActive(on); } if (!on) { continue; } int kind = sim.waiting[i]; Mesh face = faces[Picture(kind)]; MeshFilter show = c.piece.GetComponent<MeshFilter>(); if (show.sharedMesh != face) { show.sharedMesh = face; }
                if (i >= inRow) { Card from = cards[Picture(kind)]; bool out_ = from.piece.gameObject.activeSelf; c.at = eyes.InverseTransformPoint(book.TransformPoint(out_ ? from.at : new Vector3(0f, 0.06f, 0f))); c.turn = Quaternion.Inverse(eyes.rotation) * book.rotation * (out_ ? from.turn : Quaternion.identity); c.size = out_ ? from.size * 0.8f : 0.3f; } // straight off the page
                purse -= sim.Cost(kind); bool paid = purse >= 0f; bool next = i == 0; Vector3 at = Slot(i) + sway * 0.6f + Vector3.up * (0.004f * Mathf.Sin(time * 2.4f + i * 0.8f)); if (!paid) { at.y -= 0.014f; }
                c.at = Vector3.Lerp(c.at, at, quick); c.turn = Quaternion.Slerp(c.turn, Quaternion.Euler(-90f + 14f, 0f, 0f) * Quaternion.Euler(0f, 10f - 5f * i, 0f), quick); c.size = Mathf.Lerp(c.size, next ? 0.52f : 0.35f, quick);
                c.piece.localPosition = c.at; c.piece.localRotation = c.turn; c.piece.localScale = Vector3.one * c.size; Color tint = paid ? Tint(Sim.PageOf(kind)) : new Color(1f, 0.25f, 0.30f); float fresh = i == count - 1 ? Mathf.Clamp01(1f - sim.chainT / 0.25f) : 0f;
                glow.Flat(eyes.TransformPoint(c.at + Vector3.forward * 0.004f), eyes.right * (Wide * 0.85f * c.size), eyes.up * (Tall * 0.80f * c.size), tint, (next ? 0.75f + 0.2f * Mathf.Sin(time * 6f) : 0.40f) + 0.6f * fresh, Glow.Soft, 0f);
            }
            inRow = count; flyT += dt; bool flying = flyT < 0.24f; if (flyer.piece.gameObject.activeSelf != flying) { flyer.piece.gameObject.SetActive(flying); } if (!flying) { return; }
            if (flyT <= dt) { flyer.piece.GetComponent<MeshFilter>().sharedMesh = faces[Picture(sim.castKind)]; } float go = Mathf.SmoothStep(0f, 1f, flyT / 0.09f), burn = Mathf.Clamp01((flyT - 0.09f) / 0.15f); Vector3 hand = eyes.InverseTransformPoint(palm) + new Vector3(0f, 0.02f, 0.05f), place = Vector3.Lerp(flyer.at, hand, go);
            flyer.piece.localPosition = place; flyer.piece.localRotation = flyer.turn; flyer.piece.localScale = Vector3.one * Mathf.Max(0.001f, flyer.size * (1f + 0.3f * go) * (1f - burn)); Vector3 spot = eyes.TransformPoint(place); Color hot = Tint(Sim.PageOf(sim.castKind)); glow.Billboard(spot, 0.08f + 0.10f * burn, hot, 0.9f * (1f - burn), Glow.Soft); if (burn > 0f) { glow.Billboard(spot, 0.05f + 0.12f * burn, Color.white, 1f - burn, Glow.Flash, time * 6f); }
        }

        static Color Tint(int page) { return page == 0 ? new Color(1f, 0.72f, 0.30f) : page == 1 ? new Color(0.74f, 0.52f, 1f) : new Color(0.40f, 1f, 0.82f); }
    }
}
