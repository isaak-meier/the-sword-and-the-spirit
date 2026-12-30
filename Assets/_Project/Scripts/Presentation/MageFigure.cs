using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// The mage as everybody else sees her: standing, stretched out in flight, or cross-legged in the air, and wings of light that beat, glide and fold.
    /// There is one model. Sitting and flying are the same model bent into shape once at the start, and she moves between the three.
    /// </summary>
    class MageFigure
    {
        const int Inner = 0, Outer = 1; static readonly Vector3 Chest = new Vector3(0f, 1.15f, 0f);
        readonly Transform body; readonly Mesh mesh; readonly Vector3[] stand, sits, flies, now, standN, sitsN, fliesN, nowN; readonly Transform[,] wings = new Transform[2, 2]; readonly GameObject root; float sat = -1f, flown = -1f, glide, spread, yaw, pitch, bank, tucked; Vector3 last;
        public Transform Body => body;

        public MageFigure(ArtSet art, Transform parent, Color glow)
        {
            root = new GameObject("Mage, seen from the arena"); root.transform.SetParent(parent, false); mesh = Object.Instantiate(art.mage); mesh.name = "Mage"; mesh.MarkDynamic(); body = Convert.Piece("Body", mesh, art.character, root.transform);
            stand = art.mage.vertices; standN = art.mage.normals; now = art.mage.vertices; nowN = art.mage.normals; Bend(Sitting, out sits, out sitsN); Bend(Flying, out flies, out fliesN); mesh.bounds = new Bounds(Vector3.up, Vector3.one * 4f);
            var light = new Material(art.prop) { name = "Wings" }; light.SetFloat("_Outline", 0f); light.SetFloat("_Rim", 0.15f); light.SetFloat("_Glow", 0.42f); light.SetColor("_GlowColour", glow); Color pale = Color.Lerp(glow, Color.white, 0.75f), deep = Color.Lerp(glow, new Color(0.25f, 0.20f, 0.60f), 0.45f);
            for (int side = 0; side < 2; side++) { for (int part = 0; part < 2; part++) { wings[side, part] = Convert.Piece(part == Inner ? "Wing" : "Wing tip", Feathers(part, side == 0 ? -1f : 1f, pale, glow, deep), light, part == Inner ? root.transform : wings[side, Inner]); wings[side, part].GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } wings[side, Outer].localPosition = new Vector3((side == 0 ? -1f : 1f) * 0.82f, 0f, 0.05f); }
        }

        public void Layer(int layer) { if (root.layer != layer) { Audience.Put(root.transform, layer); } }

        // ---- Bending the model ----
        void Bend(System.Func<Vector3, Vector3> shape, out Vector3[] at, out Vector3[] normal)
        {
            at = new Vector3[stand.Length]; normal = new Vector3[stand.Length]; for (int i = 0; i < stand.Length; i++)
            {
                Vector3 p = stand[i], n = standN[i], a = Vector3.Cross(n, Mathf.Abs(n.y) < 0.8f ? Vector3.up : Vector3.right).normalized * 0.002f, b = Vector3.Cross(n, a).normalized * 0.002f; at[i] = shape(p);
                Vector3 u = shape(p + a) - shape(p - a), v = shape(p + b) - shape(p - b), m = Vector3.Cross(u, v); if (Vector3.Dot(Vector3.Cross(a, b), n) < 0f) { m = -m; } normal[i] = m.sqrMagnitude < 1e-14f ? n : m.normalized;
            }
        }

        static float Ramp(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, (v - from) / (to - from));
        static Vector3 Round(Vector3 p, Vector3 middle, Quaternion turn, float much) => much <= 0f ? p : Vector3.Lerp(p, middle + turn * (p - middle), much);

        // The robe spreads over crossed legs, wide at the knees and tucked in underneath. Her free hand comes down on her knee
        static Vector3 Sitting(Vector3 p)
        {
            float arm = Ramp(0.13f, 0.20f, -p.x) * Ramp(0.96f, 1.00f, p.y); p = Round(p, new Vector3(-0.16f, 1.33f, 0f), Quaternion.Euler(36f, 0f, 0f), arm); const float Hip = 0.94f; if (p.y >= Hip || arm > 0.5f) { return p; }
            float t = Mathf.Clamp01((Hip - p.y) / 0.88f), was = 0.115f + 0.26f * Mathf.Pow(t, 1.15f), r = Mathf.Sqrt(p.x * p.x + p.z * p.z), a = Mathf.Atan2(p.z, p.x), full = r / was, across = Mathf.Abs(Mathf.Cos(a)), out_ = t < 0.62f ? Mathf.Sqrt(1f - (1f - t / 0.62f) * (1f - t / 0.62f)) : 1f - 0.30f * Ramp(0.62f, 1f, t);
            float wide = 0.13f + out_ * (0.20f + 0.26f * across * across + 0.09f * Mathf.Pow(across, 6f) + (Mathf.Sin(a) > 0f ? 0.06f : -0.02f) * (1f - across)), reach = full * wide; return new Vector3(Mathf.Cos(a) * reach, Hip - 0.33f * Mathf.Pow(t, 0.75f) - 0.05f * across * out_, Mathf.Sin(a) * reach + 0.07f * out_);
        }

        // One arm out to the side, chin up, and the robe drawn out behind her
        static Vector3 Flying(Vector3 p)
        {
            p = Round(p, new Vector3(-0.16f, 1.33f, 0f), Quaternion.Euler(0f, -78f, 0f) * Quaternion.Euler(8f, 0f, 0f), Ramp(0.13f, 0.20f, -p.x) * Ramp(0.96f, 1.00f, p.y)); p = Round(p, new Vector3(0f, 1.40f, 0f), Quaternion.Euler(-46f, 0f, 0f), Ramp(1.38f, 1.46f, p.y)); if (p.y >= 0.98f) { return p; }
            float t = Mathf.Clamp01((0.98f - p.y) / 0.92f); return new Vector3(p.x * Mathf.Lerp(1f, 0.55f, t), p.y - 0.18f * t * t, p.z * Mathf.Lerp(1f, 0.60f, t) - 0.20f * t * t);
        }

        void Shape(float sit, float fly)
        {
            if (Mathf.Abs(sit - sat) < 0.002f && Mathf.Abs(fly - flown) < 0.002f) { return; } sat = sit; flown = fly; for (int i = 0; i < now.Length; i++) { Vector3 p = stand[i], n = standN[i]; now[i] = p + (sits[i] - p) * sit + (flies[i] - p) * fly; nowN[i] = (n + (sitsN[i] - n) * sit + (fliesN[i] - n) * fly).normalized; } mesh.vertices = now; mesh.normals = nowN;
        }

        // ---- Wings ----
        // x runs along the wing, the feathers point back. Three rows, the shortest on top
        static Mesh Feathers(int part, float side, Color pale, Color glow, Color deep)
        {
            var at = new List<Vector3>(); var normal = new List<Vector3>(); var lit = new List<Color>(); var rg = new List<Vector2>(); var b = new List<Vector2>(); var tri = new List<int>(); int most = part == Inner ? 6 : 8; float long_ = part == Inner ? 0.84f : 0.80f;
            for (int row = 0; row < 3; row++)
            {
                for (int i = 0; i < most; i++)
                {
                    float u = (i + 0.4f + 0.3f * (row % 2)) / most, sweep = part == Inner ? 4f + 6f * u : 10f + 62f * u * u, l = (part == Inner ? 0.62f + 0.16f * u : 0.80f + 0.16f * Mathf.Sin(u * 2.4f)) * (row == 0 ? 1f : row == 1 ? 0.62f : 0.34f); var foot = new Vector3(side * long_ * u, 0.012f * row, 0.05f + 0.05f * Mathf.Sin(u * 3.1f) - 0.02f * row); float w = l * (row == 0 ? 0.115f : 0.17f), a = sweep * Mathf.Deg2Rad;
                    Vector3 along = new Vector3(side * Mathf.Sin(a), -0.05f * row, -Mathf.Cos(a)).normalized, over = new Vector3(along.z, 0f, -along.x).normalized; Color near = row == 0 ? glow : pale, far = row == 0 ? pale : Color.Lerp(pale, glow, 0.35f); int v = at.Count;
                    Point(foot, near); Point(foot + along * (l * 0.35f) + over * (w * 0.8f), near); Point(foot + along * (l * 0.35f) - over * (w * 0.8f), near); Point(foot + along * (l * 0.78f) + over * w, far); Point(foot + along * (l * 0.78f) - over * w, far); Point(foot + along * l + Vector3.down * 0.01f, far);
                    foreach (int[] k in new[] { new[] { 0, 1, 2 }, new[] { 1, 3, 2 }, new[] { 2, 3, 4 }, new[] { 3, 5, 4 } }) { tri.AddRange(new[] { v + k[0], v + k[1], v + k[2], v + k[0], v + k[2], v + k[1] }); }
                }
            }
            var m = new Mesh { name = "Feathers" }; m.vertices = at.ToArray(); m.normals = normal.ToArray(); m.colors = lit.ToArray(); m.SetUVs(0, new Vector2[at.Count]); m.SetUVs(1, rg.ToArray()); m.SetUVs(2, b.ToArray()); m.triangles = tri.ToArray(); m.RecalculateBounds(); return m;
            void Point(Vector3 p, Color c) { at.Add(p); normal.Add(Vector3.up); lit.Add(c); Color d = Color.Lerp(c, deep, 0.55f); rg.Add(new Vector2(d.r, d.g)); b.Add(new Vector2(d.b, 0f)); }
        }

        // How high the wings are after a beat: up, hard down, and back
        static float Beat(float t) => t < 0f ? 0f : t < 0.07f ? Mathf.SmoothStep(0f, 62f, t / 0.07f) : t < 0.24f ? Mathf.SmoothStep(62f, -46f, (t - 0.07f) / 0.17f) : t < 0.62f ? Mathf.SmoothStep(-46f, 0f, (t - 0.24f) / 0.38f) : 0f;

        public void Draw(Sim sim, float facing, float scale, float time, float dt)
        {
            root.transform.localScale = Vector3.one * scale; if (scale <= 0.001f) { return; } bool bird = sim.Flies(), down = sim.downT > 0f; float pace = sim.MagePace(), sit = bird && !down ? Mathf.SmoothStep(0f, 1f, sim.sit) : 0f; Vector3 at = new Vector3(sim.mageX, sim.mageY - 1.6f, sim.mageZ);
            float want = !bird || down || sim.mageStands ? 0f : Mathf.Clamp01((pace - 3.5f) / 5f); if (sim.diving) { want = Mathf.Max(want, 0.85f); } glide = Mathf.Lerp(glide, want, 1f - Mathf.Exp(-6f * dt)); if ((at - last).sqrMagnitude > 9f) { yaw = facing; } last = at;
            // In flight she faces where she flies, otherwise where she looks
            float way = pace > 3f && glide > 0.3f ? Mathf.Atan2(sim.mageVX, sim.mageVZ) * Mathf.Rad2Deg : facing, turn = Sim.Wrap(way - yaw), step = turn * (1f - Mathf.Exp(-9f * dt)); yaw = Sim.Wrap(yaw + step); bank = Mathf.Lerp(bank, glide * Mathf.Clamp(-step / Mathf.Max(0.001f, dt) * 0.28f, -42f, 42f), 1f - Mathf.Exp(-6f * dt)); float climb = Mathf.Atan2(sim.mageVY, Mathf.Max(4f, pace)) * Mathf.Rad2Deg; pitch = Mathf.Lerp(pitch, glide * Mathf.Clamp(64f - climb * 0.75f, 15f, 125f), 1f - Mathf.Exp(-8f * dt)); Shape(sit, glide);
            if (down) { at.y = sim.mageY < 1.4f ? 0.30f : sim.mageY - 1.0f; body.SetPositionAndRotation(at, Quaternion.Euler(sim.mageY < 1.4f ? -82f : -40f, yaw, 0f)); spread = Mathf.MoveTowards(spread, 0f, dt * 5f); Wings(sim, time, 0f, dt); return; } // knocked out of the sky
            float walk = sim.mageStands ? Mathf.Clamp01(pace / 4f) : 0f, foot = sim.herStride / 1.15f * Mathf.PI, float_ = sim.mageStands ? 0f : (1f - glide) * (bird ? 0.07f : 0.18f) * Mathf.Sin(time * 1.1f); at.y += float_ - 0.30f * sit + walk * 0.035f * Mathf.Abs(Mathf.Sin(foot));
            Quaternion q = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, bank) * Quaternion.Euler(pitch + (1f - glide) * (sim.mageStands ? 5f * walk : bird ? 2f : 8f + 2f * Mathf.Sin(time * 0.8f)), 0f, (1f - glide) * (sim.mageStands ? 2.6f * walk * Mathf.Sin(foot) : 1.6f * Mathf.Sin(time * 0.6f))); body.SetPositionAndRotation(at + Chest - q * Chest, q);
            spread = Mathf.MoveTowards(spread, !bird || sim.mageStands ? 0f : 1f, dt * (sim.mageStands ? 3.5f : 6f)); Wings(sim, time, sit, dt);
        }

        void Wings(Sim sim, float time, float sit, float dt)
        {
            bool on = spread > 0.01f; Vector3 back = body.TransformPoint(new Vector3(0f, 1.30f, -0.11f)); Quaternion level = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, bank) * Quaternion.Euler(pitch * 0.30f - 4f, 0f, 0f); float still = (1f - glide) * (1f - sit), dive = sim.diving ? 1f : 0f; tucked = Mathf.Lerp(tucked, dive, 1f - Mathf.Exp(-9f * dt)); dive = tucked;
            float stroke = Beat(sim.flapT), after = Beat(sim.flapT - 0.05f), calm = sim.flapT > 0.6f ? 1f : 0f, slow = Mathf.Sin(time * 4.6f) * 17f * still * calm, slowly = Mathf.Sin(time * 4.6f - 0.7f) * 14f * still * calm, breath = 3f * Mathf.Sin(time * 1.1f);
            for (int side = 0; side < 2; side++)
            {
                Transform inner = wings[side, Inner], outer = wings[side, Outer]; if (inner.gameObject.activeSelf != on) { inner.gameObject.SetActive(on); } if (!on) { continue; } float s = side == 0 ? -1f : 1f;
                // Resting, they hang half folded behind her. In a dive they are swept back
                float high = Mathf.Lerp(14f + stroke + slow, 4f + breath, sit) * (1f - dive) + 16f * dive, sweep = Mathf.Lerp(8f, 22f, sit) + 58f * dive, tip = Mathf.Lerp(-6f + (after - stroke * 0.35f) + slowly, -44f + breath, sit) * (1f - dive), fold = Mathf.Lerp(6f, 30f, sit) + 20f * dive;
                inner.SetPositionAndRotation(back + level * new Vector3(s * 0.06f, 0f, 0f), level * Quaternion.Euler(0f, s * sweep, 0f) * Quaternion.Euler(0f, 0f, s * high)); inner.localScale = Vector3.one * (Mathf.SmoothStep(0f, 1f, spread) * 1.12f); outer.localRotation = Quaternion.Euler(0f, s * fold, 0f) * Quaternion.Euler(0f, 0f, s * tip);
            }
        }
    }
}
