using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// The spirit tree, which only a mage sees. Dark twisted wood, and a crown of glowing leaves around every blossom.
    /// Golden leaves stand around the portals that lead into it. A branch is as thick as everything that grows out of it needs.
    /// </summary>
    public class TreeView
    {
        const int Rings = 11, Sides = 9, Roots = 7, Curls = 10, Petals = 34, Limbs = Grove.MOST + Roots + Curls;
        static readonly Color Ridge = new Color32(0x4F, 0xB9, 0xB4, 255), Groove = new Color32(0x1C, 0x5A, 0x68, 255), RidgeShade = new Color32(0x23, 0x6C, 0x86, 255), GrooveShade = new Color32(0x15, 0x2F, 0x52, 255);
        static readonly Color Spirit = new Color(0.55f, 0.95f, 1f), Rich = new Color(1f, 0.90f, 0.42f);

        readonly Transform root; readonly Transform[] crowns = new Transform[Grove.MOST]; readonly MeshRenderer[] skins = new MeshRenderer[Grove.MOST]; readonly Mesh wood; readonly Vector3[] points = new Vector3[Limbs * (Rings + 1) * Sides], normals = new Vector3[Limbs * (Rings + 1) * Sides];
        readonly Vector3[] ends = new Vector3[Grove.MOST]; readonly float[] thick = new float[Grove.MOST], weight = new float[Grove.MOST], size = new float[Grove.MOST]; readonly Material ripe, rich; float shown = -1f;

        public TreeView(ArtSet art, Transform parent)
        {
            root = new GameObject("Spirit tree").transform; root.SetParent(parent, false); var bark = new Material(art.prop) { name = "Spirit bark" }; bark.SetFloat("_Outline", 0.5f); bark.SetFloat("_Glow", 0.06f); bark.SetColor("_GlowColour", Spirit);
            var lit = new Color[points.Length]; var rg = new Vector2[points.Length]; var b = new Vector2[points.Length]; var triangles = new int[Limbs * Rings * Sides * 6]; int at = 0;
            for (int n = 0; n < Limbs; n++)
            {
                for (int k = 0; k <= Rings; k++) { for (int e = 0; e < Sides; e++) { float up = 0.5f + 0.5f * Lobe(e, k / (float)Rings); int v = (n * (Rings + 1) + k) * Sides + e; lit[v] = Color.Lerp(Groove, Ridge, up); Color dark = Color.Lerp(GrooveShade, RidgeShade, up); rg[v] = new Vector2(dark.r, dark.g); b[v] = new Vector2(dark.b, 0f); } }
                for (int k = 0; k < Rings; k++) { for (int e = 0; e < Sides; e++) { int p = (n * (Rings + 1) + k) * Sides, q = p + Sides, f = (e + 1) % Sides; foreach (int v in new[] { p + e, q + e, p + f, p + f, q + e, q + f }) { triangles[at++] = v; } } }
            }
            wood = new Mesh { name = "Spirit tree" }; wood.MarkDynamic(); wood.vertices = points; wood.normals = normals; wood.colors = lit; wood.SetUVs(0, new Vector2[points.Length]); wood.SetUVs(1, rg); wood.SetUVs(2, b); wood.triangles = triangles; wood.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            NoShadow(Convert.Piece("Wood", wood, bark, root));

            Mesh[] leaves = { Crown(3, false), Crown(8, false), Crown(15, false) }; Mesh[] gold = { leaves[0], leaves[1], leaves[2] };
            ripe = Leaf(art, "Ripe leaves", Spirit, 0.30f); rich = Leaf(art, "Golden leaves", Rich, 0.52f);
            for (int i = 0; i < crowns.Length; i++) { crowns[i] = Convert.Piece("Crown", leaves[i % 3], ripe, root); crowns[i].gameObject.SetActive(false); skins[i] = NoShadow(crowns[i]); } Audience.Put(root, Audience.Mages); root.gameObject.SetActive(false);
        }

        static MeshRenderer NoShadow(Transform piece) { MeshRenderer skin = piece.GetComponent<MeshRenderer>(); skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; return skin; }
        static Material Leaf(ArtSet art, string name, Color glow, float strong) { var m = new Material(art.prop) { name = name }; m.SetFloat("_Outline", 0f); m.SetFloat("_Rim", 0.10f); m.SetFloat("_Glow", strong); m.SetColor("_GlowColour", glow); return m; }
        static float Lobe(int e, float u) { return Mathf.Cos(3f * (e * Mathf.PI * 2f / Sides) + u * 4.4f); }

        // ---- Leaves ----
        // A ragged cloud of pointed leaves, flat on top, with a few strands hanging from it
        static Mesh Crown(int seed, bool _)
        {
            var dice = new System.Random(seed); float Roll(float a, float b) => a + (b - a) * (float)dice.NextDouble(); var at = new List<Vector3>(); var normal = new List<Vector3>(); var lit = new List<Color>(); var rg = new List<Vector2>(); var bl = new List<Vector2>(); var tri = new List<int>();
            Color pale = new Color32(0xD9, 0xFF, 0xFB, 255), sky = new Color32(0x7F, 0xE4, 0xF0, 255), lime = new Color32(0xD8, 0xF5, 0x7E, 255), deep = new Color32(0x3A, 0x8F, 0xC4, 255), dusk = new Color32(0x2C, 0x62, 0xA6, 255);
            for (int i = 0; i < 210; i++)
            {
                float a = i * 2.39996f, h = Roll(-0.75f, 1f), flat = Mathf.Sqrt(Mathf.Max(0f, 1f - h * h)); var out_ = new Vector3(Mathf.Cos(a) * flat, h, Mathf.Sin(a) * flat); float lump = 0.80f + 0.22f * Mathf.Sin(a * 3f + seed) * flat + Roll(-0.12f, 0.12f); Add(new Vector3(out_.x * 1.05f, out_.y * 0.56f, out_.z * 1.05f) * lump, (out_ + new Vector3(Roll(-0.5f, 0.5f), Roll(-0.7f, 0.3f), Roll(-0.5f, 0.5f))).normalized, out_, Roll(0.24f, 0.38f), h);
            }
            for (int s = 0; s < 4; s++) { float a = s * 1.57f + seed; var top = new Vector3(Mathf.Cos(a), -0.2f, Mathf.Sin(a)) * 0.78f; int long_ = 5 + dice.Next(5); for (int i = 0; i < long_; i++) { var out_ = new Vector3(Mathf.Cos(a + i * 1.9f), -0.2f, Mathf.Sin(a + i * 1.9f)); Add(top + Vector3.down * (i * 0.13f) + out_ * (0.10f * (1f - i / (float)long_)), (Vector3.down + out_ * 0.7f).normalized, out_, 0.27f - 0.014f * i, -0.6f); } }
            var m = new Mesh { name = "Leaves" }; m.vertices = at.ToArray(); m.normals = normal.ToArray(); m.colors = lit.ToArray(); m.SetUVs(0, new Vector2[at.Count]); m.SetUVs(1, rg.ToArray()); m.SetUVs(2, bl.ToArray()); m.triangles = tri.ToArray(); return m;

            void Add(Vector3 foot, Vector3 along, Vector3 face, float l, float high)
            {
                Vector3 side = Vector3.Cross(along, face).normalized; if (side.sqrMagnitude < 0.5f) { side = Vector3.right; } Vector3 up = Vector3.Cross(side, along).normalized; Color c = Color.Lerp(sky, pale, Mathf.Clamp01(high * 0.7f + Roll(0f, 0.4f))); if (dice.Next(6) == 0) { c = lime; } Color d = Color.Lerp(dusk, deep, Mathf.Clamp01(0.5f + high * 0.5f)); int v = at.Count; float w = l * 0.24f;
                foreach (Vector3 p in new[] { foot, foot + along * (l * 0.42f) + side * w + up * (w * 0.35f), foot + along * l - up * (l * 0.12f), foot + along * (l * 0.42f) - side * w + up * (w * 0.35f) }) { at.Add(p); normal.Add((face + up * 0.4f).normalized); lit.Add(c); rg.Add(new Vector2(d.r, d.g)); bl.Add(new Vector2(d.b, 0f)); }
                foreach (int t in new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }) { tri.Add(v + t); } // seen from both sides
            }
        }

        // ---- Wood ----
        delegate Vector3 Path(float u);

        // A tube along a path. Ridges wind round it, and grown says how much of it is there already
        void Tube(int n, Path path, float from, float to, float grown, float ridge, float flare)
        {
            Vector3 side = Vector3.zero; for (int k = 0; k <= Rings; k++)
            {
                float u = k / (float)Rings, s = u * grown; Vector3 at = path(s), way = (path(Mathf.Min(1f, s + 0.02f)) - path(Mathf.Max(0f, s - 0.02f))).normalized; if (k == 0) { side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.forward : Vector3.up); } side = Vector3.ProjectOnPlane(side, way).normalized; Vector3 up = Vector3.Cross(side, way);
                float r = grown < 0.02f ? 0f : Mathf.Lerp(from, to, Mathf.Pow(u, 0.8f)) * (0.25f + 0.75f * grown) * (1f + flare * Mathf.Pow(1f - u, 5f));
                for (int e = 0; e < Sides; e++) { float a = e * Mathf.PI * 2f / Sides; Vector3 out_ = side * Mathf.Cos(a) + up * Mathf.Sin(a); int v = (n * (Rings + 1) + k) * Sides + e; points[v] = at + out_ * (r * (1f + ridge * Lobe(e, u))); normals[v] = out_; }
            }
        }

        void Grow(Grove g)
        {
            float now = g.buds[0].at.y; for (int i = 0; i < g.open; i++) { now += 1f + g.buds[i].grown; } if (now == shown) { return; } shown = now;
            for (int i = 0; i < Grove.MOST; i++) { weight[i] = i < g.open ? 0.15f + 0.85f * g.buds[i].grown : 0f; } for (int i = Grove.MOST - 1; i > 0; i--) { if (g.buds[i].from >= 0) { weight[g.buds[i].from] += weight[i]; } } for (int i = 0; i < Grove.MOST; i++) { thick[i] = 0.050f * Mathf.Pow(weight[i], 0.66f); }
            float old = g.Size(); Vector3 crown = g.buds[0].at.ToUnity(); float lean = 0.35f + 0.55f * old; ends[0] = Vector3.up;
            Tube(0, u => new Vector3(crown.x * u + lean * Mathf.Sin(u * 5.6f) * (1f - u) * (0.4f + u), crown.y * u, crown.z * u + lean * Mathf.Cos(u * 4.8f + 0.6f) * (1f - u) * u * 1.6f), thick[0] * 1.35f, thick[0] * 0.95f, 1f, 0.16f, 1.1f);
            for (int i = 1; i < Grove.MOST; i++)
            {
                Bud b = g.buds[i]; Vector3 from = g.buds[b.from].at.ToUnity(), to = b.at.ToUnity(), way = to - from; float l = way.magnitude; Vector3 side = Vector3.Cross(way, Vector3.up).normalized, start = Vector3.Lerp(ends[b.from], way / l, 0.45f).normalized * (l * 1.1f), end = (way / l + Vector3.up * (i % 3 == 0 ? 0.9f : 0.15f) + side * (0.7f * Mathf.Sin(i * 2.3f))).normalized; ends[i] = end; end *= l * 0.9f; float bend = 0.07f * l;
                Tube(i, u => { float v = u * u, w = v * u; return from * (2f * w - 3f * v + 1f) + start * (w - 2f * v + u) + to * (3f * v - 2f * w) + end * (w - v) + (side * Mathf.Sin(u * 9f + i) + Vector3.up * Mathf.Cos(u * 7f + i * 2f)) * (bend * u * (1f - u) * 2f); }, Mathf.Min(thick[i] * 1.35f, thick[b.from] * 0.92f), Mathf.Max(0.018f, thick[i] * 0.72f), i < g.open ? b.grown : 0f, 0.13f, 0.12f);
            }
            for (int i = 0; i < Roots; i++) { float a = i * 6.283f / Roots + 0.4f, l = 0.6f + (3.0f + 1.2f * Mathf.Sin(i * 2.7f)) * (0.12f + 0.88f * old), r = thick[0]; Tube(Grove.MOST + i, u => { float turn = a + 0.8f * u * Mathf.Sin(i * 1.9f), far = r * 0.5f + l * u; return new Vector3(Mathf.Sin(turn) * far, r * 2.0f * Mathf.Pow(1f - u, 2.4f) + 0.10f * Mathf.Sin(u * 8f + i) * (1f - u) - 0.06f * u, Mathf.Cos(turn) * far); }, r * 0.72f, 0.02f, 1f, 0.12f, 0f); }
            // Tendrils that roll up at the end
            for (int i = 0; i < Curls; i++)
            {
                int bud = 1 + i * 2; bool on = bud < g.open; float grown = on ? Mathf.Clamp01(weight[bud] / 3f) : 0f; Vector3 foot = g.buds[bud].at.ToUnity(), out_ = new Vector3(foot.x, 0f, foot.z).normalized, across = Vector3.Cross(Vector3.up, out_) * (i % 2 == 0 ? 1f : -1f); float big = 0.55f + 0.35f * Mathf.Abs(Mathf.Sin(i * 1.7f));
                Tube(Grove.MOST + Roots + i, u => { float a = u * 8.2f - 1.57f, r = big * (1f - 0.86f * u); Vector3 middle = foot + across * (0.25f + big * 0.5f) + Vector3.down * (big * 0.2f) + Vector3.up * big; return Vector3.Lerp(foot, middle + across * (Mathf.Cos(a) * r) + Vector3.up * (Mathf.Sin(a) * r), Mathf.Clamp01(u * 6f)); }, 0.075f, 0.018f, grown, 0.05f, 0f);
            }
            wood.vertices = points; wood.normals = normals;
        }

        // ---- Every frame ----
        public void Draw(Sim sim, GlowSheet glow, Audience audience, float time, float dt)
        {
            int mages = audience.MageBits(); bool seen = mages != 0; if (root.gameObject.activeSelf != seen) { root.gameObject.SetActive(seen); } if (!seen) { return; } glow.For(mages); Grove g = sim.tree; Grow(g); float old = g.Size();
            for (int i = 0; i < Grove.MOST; i++)
            {
                Bud b = g.buds[i]; bool on = i < g.open && b.grown > 0.55f; if (crowns[i].gameObject.activeSelf != on) { crowns[i].gameObject.SetActive(on); if (!on) { size[i] = 0f; } } if (!on) { continue; }
                bool gate = false; foreach (Portal p in g.portals) { if (p.on && p.bud == i) { gate = true; } } bool twig = i > 0 && i % Grove.EACH == 0; Material skin = gate ? rich : ripe; if (skins[i].sharedMaterial != skin) { skins[i].sharedMaterial = skin; }
                float want = (b.grown - 0.5f) * 2f * (i == 0 ? 1.15f + 0.8f * old : 1.15f + 0.30f * Mathf.Sin(i * 1.7f)) * (gate ? 0.78f : twig ? 0.85f : 1f); size[i] = Mathf.Lerp(size[i], want, 1f - Mathf.Exp(-7f * dt));
                Vector3 at = b.at.ToUnity(); float near = 99f; foreach (Viewer v in audience) { if ((mages & v.Bit) != 0) { near = Mathf.Min(near, (at - v.eye.position).magnitude); } } float clear = Mathf.Lerp(0.25f, 1f, Mathf.Clamp01((near - 2.2f) / 3f)); // it draws back from her face
                crowns[i].SetPositionAndRotation(at + Vector3.up * 0.12f, Quaternion.Euler(4f * Mathf.Sin(time * 0.9f + i), i * 77f, 4f * Mathf.Sin(time * 0.7f + i * 2f))); crowns[i].localScale = Vector3.one * (size[i] * clear);
                if (gate) { continue; } Color c = Spirit; float beat = 1f + 0.10f * Mathf.Sin(time * 2.4f + i); glow.Billboard(at, 1.9f * size[i] * clear * beat, c, 0.30f, Glow.Soft); glow.Billboard(at + Vector3.up * 0.1f, 0.42f * size[i] * clear * beat, Color.white, 0.95f, Glow.Soft);
            }
            // A light in the wood, and the ground around the roots
            float r = thick[0]; for (int i = 0; i < 2; i++) { float a = i * 3.1416f + 0.5f; var side = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); glow.Flat(side * (r * 1.9f) + Vector3.up * (0.6f + r * 1.5f), Vector3.Cross(side, Vector3.up) * (r * 0.75f), Vector3.up * (r * 1.35f), Color.Lerp(Spirit, Color.white, 0.6f), 0.95f, Glow.Soft, 0f); }
            glow.Billboard(Vector3.up * (0.6f + r * 1.5f), 1.0f + 2.2f * r, Spirit, 0.35f, Glow.Soft); float pool = 1.2f + 4.5f * old; glow.Flat(Vector3.up * 0.05f, Vector3.right * pool, Vector3.forward * pool, Spirit, 0.45f, Glow.Soft, 0f);
            // Petals come loose and sink
            for (int i = 0; i < Petals; i++)
            {
                int bud = i * 7 % Mathf.Max(1, g.open); float life = Mathf.Repeat(time * (0.075f + 0.02f * (i % 4)) + i * 0.37f, 1f); Vector3 at = g.buds[bud].at.ToUnity(); at += new Vector3(Mathf.Sin(i * 2.4f) * 1.2f + 0.8f * Mathf.Sin(life * 9f + i), 0f, Mathf.Cos(i * 1.9f) * 1.2f + 0.8f * Mathf.Cos(life * 7f + i)); at.y *= 1f - life; float turn = life * 14f + i; Vector3 along = new Vector3(Mathf.Sin(turn), 0.5f * Mathf.Cos(turn * 0.7f), Mathf.Cos(turn)) * 0.13f; glow.Streak(at - along, at + along, 0.055f, i % 5 == 0 ? Rich : Color.Lerp(Spirit, Color.white, 0.5f), 0.95f * Mathf.Sin(life * Mathf.PI));
            }
            Viewer ours = audience.Mage(sim), theirs = sim.rival == null ? null : audience.Mage(sim.rival); for (int i = 0; i < Grove.PORTALS; i++)
            {
                Portal p = g.portals[i]; if (!p.on || p.age <= 0f) { continue; } int who = p.who == 0 ? mages : ((p.who & 1) != 0 && ours != null ? ours.Bit : 0) | ((p.who & 2) != 0 && theirs != null ? theirs.Bit : 0); if (who == 0) { continue; } glow.For(who); Gate(glow, g.At(i).ToUnity(), Mathf.SmoothStep(0f, 1f, p.age / 0.6f), time + i * 3f);
            }
            glow.ForAll();
        }

        // A way in: a deep blue hole with a bright edge, and light that winds into it
        static void Gate(GlowSheet glow, Vector3 at, float open, float time)
        {
            float r = 1.45f * open * (1f + 0.03f * Mathf.Sin(time * 3f)), wave = Mathf.Repeat(time * 0.6f, 1f); glow.Billboard(at, r * 1.9f, Spirit, 0.35f * open, Glow.Soft); glow.Billboard(at, r * 1.02f, new Color(0.06f, 0.10f, 0.34f), 0.95f * open, Glow.Soft); glow.Billboard(at, r * 0.80f, new Color(0.10f, 0.05f, 0.30f), 0.95f * open, Glow.Soft);
            glow.Billboard(at, r * 1.25f, Rich, 0.95f * open, Glow.MagicCircle, time * 0.7f); glow.Billboard(at, r * (1.35f + 0.25f * wave), Spirit, 0.8f * open * (1f - wave), Glow.Shockwave); glow.Billboard(at, 0.55f * r, Color.white, 0.55f * open, Glow.Flash, time * 1.5f);
            for (int i = 0; i < 12; i++) { float u = Mathf.Repeat(time * 0.45f + i / 12f, 1f), a = i * 2.4f + u * 5f, far = r * 2.1f * (1f - u); Vector3 p = at + new Vector3(Mathf.Cos(a) * far, Mathf.Sin(a * 0.9f + i) * far * 0.7f, Mathf.Sin(a) * far); glow.Billboard(p, 0.17f * (1f - 0.6f * u), i % 3 == 0 ? Rich : Color.Lerp(Spirit, Color.white, 0.5f), Mathf.Clamp01(u * 4f) * open, Glow.Flash, time * 4f + i); }
        }
    }
}
