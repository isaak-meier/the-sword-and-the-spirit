using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Everything the mage's cards bring into the arena, and the two things only a mage sees: the spirit tree and the marks.</summary>
    public class MagicView
    {
        class Minion { public Transform body, blade, bow; public readonly Transform[] wings = new Transform[2]; public Material skin; }
        static readonly Color Bark = new Color32(0xD8, 0xFB, 0xF0, 255), BarkShade = new Color32(0x6F, 0xB4, 0xD6, 255), Blossom = new Color(1f, 0.62f, 0.86f), Rich = new Color(1f, 0.86f, 0.45f), Danger = new Color(1f, 0.22f, 0.26f);

        readonly ArtSet art; readonly bool enemy; readonly Color attackers; readonly GlowSheet glow; readonly Transform tree, boulder; readonly Mesh wood; readonly Vector3[] points, normals; float shown = -1f; readonly Minion[] minions = new Minion[28 - Sim.OLD_FOES]; Vector3 roll;

        /// <param name="ghost">the body of a minion in this team's list of attackers</param>
        public MagicView(ArtSet art, Mesh ghost, Color attackers, Transform parent, bool enemy)
        {
            this.art = art; this.attackers = attackers; this.enemy = enemy; glow = new GlowSheet("Card glow", art, parent, 420);
            for (int i = 0; i < minions.Length; i++) { minions[i] = Make(ghost, parent); }
            var stone = new PropBuilder(); stone.Round(new[] { -0.95f, -0.80f, -0.35f, 0.30f, 0.78f, 0.95f }, new[] { 0f, 0.55f, 0.98f, 0.92f, 0.50f, 0f }, new Color32(0xE0, 0x8A, 0x62, 255), new Color32(0x8C, 0x4A, 0x5C, 255), 7);
            boulder = Convert.Piece("Boulder", stone.Done("Boulder"), art.prop, parent); boulder.gameObject.SetActive(false); if (enemy) { return; }

            // One mesh for the whole tree: a curved tube for every branch, and roots
            var skin = new Material(art.prop) { name = "Spirit bark" }; skin.SetFloat("_Glow", 0.35f); skin.SetColor("_GlowColour", new Color(0.62f, 1f, 0.90f)); int count = (Grove.MOST + Roots) * (Rings + 1) * Sides; points = new Vector3[count]; normals = new Vector3[count];
            var lit = new Color[count]; var rg = new Vector2[count]; var b = new Vector2[count]; var triangles = new int[(Grove.MOST + Roots) * Rings * Sides * 6]; int at = 0; for (int i = 0; i < count; i++) { lit[i] = Bark; rg[i] = new Vector2(BarkShade.r, BarkShade.g); b[i] = new Vector2(BarkShade.b, 0f); }
            for (int n = 0; n < Grove.MOST + Roots; n++) { for (int k = 0; k < Rings; k++) { for (int e = 0; e < Sides; e++) { int p = (n * (Rings + 1) + k) * Sides, q = p + Sides, f = (e + 1) % Sides; foreach (int v in new[] { p + e, q + e, p + f, p + f, q + e, q + f }) { triangles[at++] = v; } } } }
            wood = new Mesh { name = "Spirit tree" }; wood.MarkDynamic(); wood.vertices = points; wood.normals = normals; wood.colors = lit; wood.SetUVs(0, new Vector2[count]); wood.SetUVs(1, rg); wood.SetUVs(2, b); wood.triangles = triangles; wood.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            tree = Convert.Piece("Spirit tree", wood, skin, parent); tree.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; tree.gameObject.SetActive(false);
        }

        const int Rings = 7, Sides = 6, Roots = 6;

        // A tube from one place to another by way of a third, thinner towards its end. grown = how much of it is there
        void Tube(int n, Vector3 from, Vector3 by, Vector3 to, float thick, float thin, float grown)
        {
            Vector3 last = Vector3.zero; for (int k = 0; k <= Rings; k++)
            {
                float u = grown * k / Rings; Vector3 at = Vector3.Lerp(Vector3.Lerp(from, by, u), Vector3.Lerp(by, to, u), u), way = Vector3.Lerp(by - from, to - by, u).normalized, side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.94f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(side, way); float r = grown < 0.02f ? 0f : k == Rings ? 0f : Mathf.Lerp(thick, thin, u) * (0.35f + 0.65f * grown); if (k == Rings) { r = thin * 0.5f * grown; } last = at;
                for (int e = 0; e < Sides; e++) { float a = e * Mathf.PI * 2f / Sides; Vector3 out_ = side * Mathf.Cos(a) + up * Mathf.Sin(a); int v = (n * (Rings + 1) + k) * Sides + e; points[v] = at + out_ * r; normals[v] = out_; }
            }
        }

        void Grow(Grove g)
        {
            float now = g.open; for (int i = 0; i < g.open; i++) { now += g.buds[i].grown; } if (now == shown) { return; } shown = now; float size = g.Size();
            for (int i = 0; i < Grove.MOST; i++)
            {
                Bud b = g.buds[i]; float grown = i < g.open ? b.grown : 0f; Vector3 from = b.from < 0 ? Vector3.zero : g.buds[b.from].at.ToUnity(), to = b.at.ToUnity(), way = to - from; float thin = Thick(i + 14, size) * 0.8f;
                Tube(i, from, b.from < 0 ? new Vector3(0.35f, 1.8f, -0.2f) : from + way * 0.5f + Vector3.up * (0.24f * way.magnitude) + new Vector3(Mathf.Sin(i * 2.1f), 0f, Mathf.Cos(i * 1.3f)) * (0.12f * way.magnitude), to, b.from < 0 ? 0.22f + 0.75f * size : Mathf.Min(Thick(i, size), 0.14f + 0.28f * size), b.from < 0 ? 0.14f + 0.45f * size : thin, grown);
            }
            for (int i = 0; i < Roots; i++) { float a = i * 1.047f + 0.4f, l = 0.7f + 3.6f * size + 0.5f * Mathf.Sin(i * 2.7f) * size; var out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); Tube(Grove.MOST + i, Vector3.up * (0.5f + 0.8f * size), out_ * (l * 0.35f) + Vector3.up * 0.12f, out_ * l - Vector3.up * 0.1f, 0.12f + 0.36f * size, 0.03f, 1f); }
            wood.vertices = points; wood.normals = normals;
        }
        static float Thick(int i, float size) { return Mathf.Lerp(0.12f, 0.035f, i / 34f) * (1f + 1.0f * size); }

        Minion Make(Mesh ghost, Transform parent)
        {
            var m = new Minion { skin = new Material(art.character) }; m.body = Convert.Piece("Minion", ghost, m.skin, parent); m.blade = Convert.Piece("Minion's sword", art.Sword(1), art.character, m.body); m.blade.localScale = Vector3.one * 0.42f;
            var wood = new PropBuilder(); wood.Round(new[] { 0f, 0.5f, 1f }, new[] { 0.022f, 0.028f, 0.008f }, new Color32(0x7A, 0x3E, 0x34, 255), new Color32(0x45, 0x1E, 0x3A, 255)); Mesh limb = wood.Done("Limb"); m.bow = new GameObject("Minion's bow").transform; m.bow.SetParent(m.body, false);
            for (int k = 0; k < 2; k++) { Transform half = Convert.Piece("Limb", limb, art.prop, m.bow); half.localRotation = Quaternion.LookRotation(new Vector3(0f, k == 0 ? 1f : -1f, -0.45f)); half.localScale = new Vector3(1f, 1f, 0.36f); }
            for (int k = 0; k < 2; k++) { var feather = new PropBuilder(); feather.Vane(k == 0 ? 0f : 180f, -0.16f, 0.22f, 0.62f, attackers, Color.Lerp(attackers, new Color(0.30f, 0.42f, 0.75f), 0.45f)); m.wings[k] = Convert.Piece("Wing", feather.Done("Wing"), art.prop, m.body); }
            m.body.gameObject.SetActive(false); return m;
        }

        public void Draw(Sim sim, Transform view, float dt)
        {
            glow.Begin(view); float time = Time.time; bool mage = sim.mageMode && sim.swoop > 0.5f;
            for (int i = 0; i < minions.Length; i++) { Draw(minions[i], sim.foes[Sim.OLD_FOES + i], i, time); }
            foreach (Bolt b in sim.bolts) { if (b.on) { Vector3 at = b.at.ToUnity(), way = b.v.ToUnity().normalized; glow.Streak(at - way * 0.75f, at + way * 0.25f, 0.06f, attackers, 1f); glow.Billboard(at + way * 0.2f, 0.14f, Color.white, 0.9f, Glow.Soft); } }
            Stone(sim, dt); Cracks(sim, time); Beam(sim); if (!enemy) { Tree(sim, mage, time); if (sim.Magic() && sim.mageMode) { Aim(sim, time); Marks(sim, time); } }
            glow.End();
        }

        // ---- Minions ----
        void Draw(Minion m, Foe f, int i, float time)
        {
            bool on = f.on && f.kind > 0; if (m.body.gameObject.activeSelf != on) { m.body.gameObject.SetActive(on); } if (!on) { return; }
            bool sword = f.kind == Sim.MINION_SWORD, bow = f.kind == Sim.MINION_BOW, bird = f.kind == Sim.MINION_BIRD; if (m.blade.gameObject.activeSelf != sword) { m.blade.gameObject.SetActive(sword); } if (m.bow.gameObject.activeSelf != bow) { m.bow.gameObject.SetActive(bow); } for (int k = 0; k < 2; k++) { if (m.wings[k].gameObject.activeSelf != bird) { m.wings[k].gameObject.SetActive(bird); } }
            float run = new Vector2(f.v.x, f.v.z).magnitude, wind = Mathf.Clamp01(f.wind / (bow ? Sim.BOW_WIND : bird ? Sim.FOE_WIND : Sim.MINION_WIND)), grow = (bird ? 1.15f : 1.95f) * Mathf.SmoothStep(0f, 1f, f.age / 0.3f), step = bird ? 0f : Mathf.Abs(Mathf.Sin(time * 9f + i)) * 0.10f * Mathf.Clamp01(run / 3f);
            Vector3 at = f.at.ToUnity() + Vector3.up * (0.04f + step); m.body.localScale = Vector3.one * grow; m.body.SetPositionAndRotation(at, Quaternion.Euler(bird ? Mathf.Clamp(-f.v.y * 5f, -45f, 55f) : Mathf.Clamp(run * 2.5f, 0f, 12f) - 14f * wind, f.turn, 0f));
            m.skin.SetFloat("_Glow", f.hurt < 0.10f ? 1f : wind > 0f ? 0.30f + 0.30f * Mathf.Sin(time * 40f) : 0f);
            if (sword) { float swing = f.rest > 0.85f && f.age > 1f ? Mathf.Clamp01((1.1f - f.rest) / 0.16f) : 0f, pitch = wind > 0f ? Mathf.Lerp(-35f, -140f, Mathf.SmoothStep(0f, 1f, wind)) : swing > 0f ? Mathf.Lerp(-140f, 40f, swing) : -35f; m.blade.localPosition = new Vector3(0.20f, 0.30f, 0.12f); m.blade.localRotation = Quaternion.Euler(pitch, 0f, 0f); }
            if (bow) { m.bow.localPosition = new Vector3(-0.04f, 0.32f, 0.26f); m.bow.localRotation = Quaternion.identity; Vector3 top = m.bow.TransformPoint(0f, 0.33f, -0.15f), low = m.bow.TransformPoint(0f, -0.33f, -0.15f), nock = m.bow.TransformPoint(0f, 0f, -0.15f - 0.16f * wind); glow.Streak(top, nock, 0.018f, Color.white, 0.8f); glow.Streak(low, nock, 0.018f, Color.white, 0.8f); if (wind > 0f) { glow.Streak(nock, nock + m.body.forward * 0.8f, 0.035f, attackers, 0.5f + 0.5f * wind); glow.Billboard(nock + m.body.forward * 0.8f, 0.10f + 0.14f * wind, attackers, wind, Glow.Flash, time * 5f); } }
            if (bird) { float flap = f.wind > Sim.FOE_WIND ? -50f : 28f * Mathf.Sin(time * (wind > 0f ? 26f : 13f) + i); for (int k = 0; k < 2; k++) { m.wings[k].localPosition = new Vector3(k == 0 ? 0.10f : -0.10f, 0.30f, 0f); m.wings[k].localRotation = Quaternion.Euler(0f, 0f, k == 0 ? flap : -flap); } if (f.wind > Sim.FOE_WIND) { glow.Streak(at + Vector3.up * 0.3f, at + Vector3.up * 0.3f - f.v.ToUnity() * 0.13f, 0.16f, attackers, 0.8f); } }
            glow.Billboard(at + Vector3.up * 0.3f * grow, 0.50f * grow, attackers, 0.22f + 0.4f * wind, Glow.Soft); if (f.age < 0.9f) { float r = 0.8f + f.age; glow.Flat(new Vector3(f.at.x, 0.05f, f.at.z), Vector3.right * r, Vector3.forward * r, attackers, 1f - f.age / 0.9f, Glow.MagicCircle, -time * 2.5f); }
        }

        // ---- Spells ----
        void Stone(Sim sim, float dt)
        {
            Boulder b = sim.boulder; if (boulder.gameObject.activeSelf != b.on) { boulder.gameObject.SetActive(b.on); roll = Vector3.zero; } if (!b.on) { return; }
            Vector3 at = b.at.ToUnity(), v = b.v.ToUnity(); roll += new Vector3(v.z, 0f, -v.x) * (55f * dt); boulder.SetPositionAndRotation(at, Quaternion.Euler(roll)); Color c = art.spells[1];
            float left = 1f - b.t / sim.boulder_time; glow.Billboard(at, 1.9f, c, 0.45f, Glow.Soft); glow.Flat(new Vector3(at.x, 0.06f, at.z), Vector3.right * (0.5f + 1.3f * left), Vector3.forward * (0.5f + 1.3f * left), enemy ? Danger : c, 0.9f, Glow.Shockwave, 0f); if (v.sqrMagnitude > 9f) { glow.Streak(at, at - v * 0.16f, 0.55f, c, 0.55f); }
        }

        // The ground shivers first. That is the time to jump
        void Cracks(Sim sim, float time)
        {
            Quake q = sim.quake; if (!q.on) { return; } Color c = enemy ? Danger : art.spells[1]; float k = Mathf.Clamp01(q.t / Sim.QUAKE_WAIT), fade = q.done ? Mathf.Clamp01(1f - (q.t - Sim.QUAKE_WAIT) / 0.8f) : 1f, r = sim.quake_radius; Vector3 at = q.at.ToUnity() + Vector3.up * 0.06f;
            glow.Flat(at, Vector3.right * r, Vector3.forward * r, c, (0.35f + 0.6f * k) * fade, Glow.MagicCircle, time * 2f); if (!q.done) { float s = r * k; glow.Flat(at, Vector3.right * s, Vector3.forward * s, c, 0.9f, Glow.Shockwave, 0f); return; }
            for (int i = 0; i < 9; i++) { Vector3 last = at; float a = i * 0.698f + q.at.x; for (int n = 1; n <= 4; n++) { a += 0.42f * Mathf.Sin(i * 3.1f + n * 2.3f); Vector3 next = last + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * (r * 0.26f); glow.Streak(last, next, 0.20f * (1.2f - n * 0.2f), c, fade); last = next; } }
        }

        void Beam(Sim sim) { if (sim.lanceT > 0.35f) { return; } float k = 1f - sim.lanceT / 0.35f; Vector3 from = sim.lanceFrom.ToUnity(), to = sim.lanceTo.ToUnity(); Color c = enemy ? Danger : art.spells[0]; glow.Beam(from, to, 0.34f * k, c, k, 0f); glow.Beam(from, to, 0.12f * k, Color.white, k, 0f); glow.Billboard(to, 1.5f * k, c, k, Glow.Flash, 2f); }

        // ---- What she is about to do ----
        void Aim(Sim sim, float time)
        {
            int kind = sim.boulder.on ? Sim.BOULDER : sim.Card(); if (kind == Sim.NO_CARD) { Vector3 rest = sim.starSpot.ToUnity() + Vector3.up * 0.04f; glow.Flat(rest, Vector3.right * 0.5f, Vector3.forward * 0.5f, Color.white, 0.45f, Glow.Shockwave, 0f); return; }
            Color c = art.spells[Sim.PageOf(kind)]; bool can = sim.mana >= sim.Price() || sim.boulder.on; if (!can) { c = Color.Lerp(c, Color.gray, 0.8f); } float strong = can ? 0.9f : 0.4f; Vector3 spot = Sim.PageOf(kind) == 0 || kind == Sim.BOULDER ? sim.starSpot.ToUnity() : new Vector3(sim.spotX, 0f, sim.spotZ); float beat = 1f + 0.03f * Mathf.Sin(time * 4f);
            if (sim.aimMage && (kind == Sim.STAR || kind == Sim.LANCE || kind == Sim.BOULDER)) { glow.Billboard(new Vector3(sim.rival.mageX, sim.rival.mageY - 0.7f, sim.rival.mageZ), 1.9f * beat, c, strong, Glow.MagicCircle, time * 1.2f); return; }
            if (sim.holding && kind == Sim.PILLAR)
            {
                var foot = new Vector3(sim.holdX, 0.05f, sim.holdZ); Vector3 top = foot + Vector3.up * sim.holdHigh; Corners(foot, top, 0.86f, c); glow.Flat(top, Vector3.right * 0.95f, Vector3.forward * 0.95f, c, 1f, Glow.MagicCircle, time); glow.Flat(foot, Vector3.right * 1.15f, Vector3.forward * 1.15f, c, 0.7f, Glow.MagicCircle, -time); return;
            }
            if (sim.holding && kind == Sim.WALL)
            {
                int n = sim.WallStones(); var from = new Vector3(sim.holdX, 0.05f, sim.holdZ); Vector3 way = new Vector3(sim.spotX, 0.05f, sim.spotZ) - from; way = way.sqrMagnitude < 0.01f ? Vector3.zero : way.normalized;
                for (int i = 0; i < n; i++) { Vector3 at = from + way * (Sim.WALL_STEP * i); glow.Flat(at, Vector3.right * 0.8f, Vector3.forward * 0.8f, c, 0.9f, Glow.MagicCircle, time + i); glow.Streak(at, at + Vector3.up * Sim.STONE_H, 0.30f, c, 0.55f); } return;
            }
            float size = kind == Sim.STAR ? sim.star_radius : kind == Sim.COMET ? sim.comet_radius : kind == Sim.LANCE ? 0.55f : kind == Sim.QUAKE ? sim.quake_radius : kind == Sim.BOULDER ? 0.9f : 1.05f; size *= beat; glow.Flat(spot + Vector3.up * 0.04f, Vector3.right * size, Vector3.forward * size, c, strong, Glow.MagicCircle, time * 0.6f);
            if (kind == Sim.PILLAR) { Corners(spot, spot + Vector3.up * Sim.STONE_H, 0.86f, c); }
        }
        void Corners(Vector3 foot, Vector3 top, float half, Color c) { for (int i = 0; i < 4; i++) { var off = new Vector3(i < 2 ? half : -half, 0f, i % 2 == 0 ? half : -half); glow.Streak(foot + off, new Vector3(foot.x, top.y, foot.z) + off, 0.06f, c, 0.8f); } }

        // Her way out, and theirs once she has found it. Where she sent her minions
        void Marks(Sim sim, float time)
        {
            var eye = new Vector3(sim.mageX, sim.mageY, sim.mageZ); if (sim.markOn && (sim.mark.ToUnity() - eye).magnitude > 3.5f) { Rune(sim.mark.ToUnity(), sim.SmellsTrap() ? Danger : sim.markCool > 0f ? new Color(0.6f, 0.65f, 0.8f) : SpellView.WardColour, time, sim.SmellsTrap() ? 22f : 3f); }
            if (sim.rival != null && sim.rival.markOn && sim.rival.markSeen && (sim.rival.mark.ToUnity() - eye).magnitude > 3.5f) { Rune(sim.rival.mark.ToUnity(), sim.rival.trapped ? new Color(0.75f, 0.35f, 1f) : Danger, time, 4f); }
            if (sim.minionOrder == Sim.RALLY) { var at = new Vector3(sim.rallyX, 0.07f, sim.rallyZ); float r = 1.3f + Mathf.Max(0f, 1f - sim.orderT) * 1.5f; glow.Flat(at, Vector3.right * r, Vector3.forward * r, art.spells[2], 0.8f, Glow.MagicCircle, -time); glow.Streak(at, at + Vector3.up * 2.6f, 0.10f, art.spells[2], 0.9f); }
            else if (sim.minionOrder != Sim.FREE && sim.rival != null) { Vector3 at = sim.minionOrder == Sim.AT_MAGE ? new Vector3(sim.rival.mageX, sim.rival.mageY + 1.0f, sim.rival.mageZ) : new Vector3(sim.rival.x, sim.rival.y + 2.9f, sim.rival.z); glow.Billboard(at + Vector3.up * (0.15f * Mathf.Sin(time * 6f)), 0.55f, art.spells[2], 1f, Glow.Flash, time); }
        }
        void Rune(Vector3 at, Color c, float time, float pace) { float r = 1.05f + 0.05f * Mathf.Sin(time * pace); glow.Billboard(at, r, c, 0.9f, Glow.MagicCircle, time * 0.7f); glow.Flat(at + Vector3.down * 0.9f, Vector3.right * r, Vector3.forward * r, c, 0.8f, Glow.MagicCircle, -time); glow.Billboard(at, 0.5f, c, 0.6f, Glow.Soft); }

        // ---- The tree ----
        void Tree(Sim sim, bool seen, float time)
        {
            seen = seen && sim.Magic(); if (tree.gameObject.activeSelf != seen) { tree.gameObject.SetActive(seen); } if (!seen) { return; } Grove g = sim.tree; Grow(g);
            for (int i = 0; i < Grove.MOST; i++)
            {
                Bud b = g.buds[i]; if (i >= g.open) { break; } Vector3 to = b.at.ToUnity(); if (b.grown < 1f) { continue; }
                Color c = g.Fresh(i) ? Rich : Blossom; bool ripe = b.fruit >= 1f; float r = (0.12f + 0.26f * b.fruit) * (ripe ? 1f + 0.12f * Mathf.Sin(time * 3f + i) : 1f); glow.Billboard(to, r * 2.4f, c, ripe ? 0.65f : 0.15f, Glow.Soft); glow.Billboard(to, r * 1.5f, ripe ? c : BarkShade, ripe ? 1f : 0.35f, Glow.Flash, i + time * 0.4f); if (ripe) { glow.Billboard(to, r * 0.55f, Color.white, 0.9f, Glow.Soft); }
                if (ripe) { glow.Flat(new Vector3(to.x, 0.05f, to.z), Vector3.right * 0.7f, Vector3.forward * 0.7f, c, 0.35f, Glow.Shockwave, 0f); }
            }
            if (sim.feeding >= 0) { Vector3 at = g.buds[sim.feeding].at.ToUnity(), her = sim.MageHand().ToUnity(); float k = sim.feedT / sim.tree_time; for (int i = 0; i < 6; i++) { float a = Mathf.Repeat(i / 6f + time * 1.8f, 1f); Vector3 p = Vector3.Lerp(at, her, a * a) + new Vector3(Mathf.Sin(a * 9f + i), Mathf.Cos(a * 7f + i), 0f) * (0.35f * (1f - a)); glow.Billboard(p, 0.17f * (1.2f - a), Rich, 1f, Glow.Flash, time * 5f + i); } glow.Billboard(at, 1.6f - k, Rich, 0.8f, Glow.Shockwave); }
        }
    }
}
