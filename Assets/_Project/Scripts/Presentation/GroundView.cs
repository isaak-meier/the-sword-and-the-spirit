using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// Quicksand and the air shield. The sand turns slowly, and arms of it reach out, wave about, and take hold of the legs of whoever wades in.
    /// The shield is nothing but wind: lines of it running over the front and the top, and a bright edge where it ends.
    /// </summary>
    class GroundView
    {
        const int Arms = 8, Fingers = 4, Limbs = Arms * (1 + Fingers), Rings = 8, Sides = 6;
        static readonly Color Sand = new Color32(0xF2, 0xC8, 0x86, 255), Wet = new Color32(0xB8, 0x74, 0x4E, 255), SandShade = new Color32(0xA8, 0x66, 0x5C, 255), WetShade = new Color32(0x6E, 0x3C, 0x52, 255);

        class Pit { public Transform disc, arms; public Mesh mesh; public readonly Vector3[] points = new Vector3[Limbs * (Rings + 1) * Sides], normals = new Vector3[Limbs * (Rings + 1) * Sides], roots = new Vector3[Arms], hands = new Vector3[Arms]; public bool live; }

        readonly Pit[] pits = new Pit[3]; readonly GlowSheet wind; readonly Color team, air; readonly bool enemy;

        public GroundView(ArtSet art, Color team, Transform parent, bool enemy)
        {
            this.team = team; this.enemy = enemy; air = enemy ? new Color(1f, 0.72f, 0.70f) : new Color(0.72f, 0.97f, 1f); wind = new GlowSheet("Wind", art, parent, 40); BuildAir(art, parent); Mesh disc = Disc(); int[] triangles = new int[Limbs * Rings * Sides * 6]; int at = 0;
            for (int n = 0; n < Limbs; n++) { for (int k = 0; k < Rings; k++) { for (int e = 0; e < Sides; e++) { int p = (n * (Rings + 1) + k) * Sides, q = p + Sides, f = (e + 1) % Sides; foreach (int v in new[] { p + e, q + e, p + f, p + f, q + e, q + f }) { triangles[at++] = v; } } } }
            for (int i = 0; i < pits.Length; i++)
            {
                var p = new Pit { mesh = new Mesh { name = "Sand arms" } }; int count = p.points.Length; var lit = new Color[count]; var rg = new Vector2[count]; var b = new Vector2[count];
                for (int v = 0; v < count; v++) { float u = v / Sides % (Rings + 1) / (float)Rings, stripe = 0.5f + 0.5f * Mathf.Sin(v / Sides * 2.1f + v % Sides * 1.05f); lit[v] = Color.Lerp(Wet, Sand, 0.25f + 0.55f * u + 0.2f * stripe); Color dark = Color.Lerp(WetShade, SandShade, 0.4f + 0.6f * u); rg[v] = new Vector2(dark.r, dark.g); b[v] = new Vector2(dark.b, 0f); }
                p.mesh.MarkDynamic(); p.mesh.vertices = p.points; p.mesh.normals = p.normals; p.mesh.colors = lit; p.mesh.SetUVs(0, new Vector2[count]); p.mesh.SetUVs(1, rg); p.mesh.SetUVs(2, b); p.mesh.triangles = triangles; p.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
                p.disc = Convert.Piece("Quicksand", disc, art.prop, parent); p.disc.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; p.arms = Convert.Piece("Sand arms", p.mesh, art.prop, parent); p.disc.gameObject.SetActive(false); p.arms.gameObject.SetActive(false); pits[i] = p;
            }
        }

        // One metre across. Ridges of sand run round it towards the middle, where it dips
        static Mesh Disc()
        {
            const int Round = 40, Out = 12; var at = new Vector3[Round * (Out + 1)]; var normal = new Vector3[at.Length]; var lit = new Color[at.Length]; var rg = new Vector2[at.Length]; var b = new Vector2[at.Length]; var tri = new int[Round * Out * 6]; int n = 0;
            float High(float a, float r) => (0.055f + 0.022f * Mathf.Sin(a * 4f + r * 13f) * Mathf.Clamp01(r * 3f) + 0.030f * Mathf.SmoothStep(0f, 1f, r)) * Mathf.Clamp01((1.02f - r) * 9f) + 0.004f;
            for (int k = 0; k <= Out; k++)
            {
                for (int i = 0; i < Round; i++)
                {
                    float r = k / (float)Out, a = i * Mathf.PI * 2f / Round, wave = 0.5f + 0.5f * Mathf.Sin(a * 4f + r * 13f), edge = r * (1f + (k == Out ? 0.035f * Mathf.Sin(i * 2.7f) : 0f)); int v = k * Round + i; at[v] = new Vector3(Mathf.Cos(a) * edge, High(a, r), Mathf.Sin(a) * edge);
                    float dr = (High(a, r + 0.02f) - High(a, r - 0.02f)) / 0.04f, da = (High(a + 0.05f, r) - High(a - 0.05f, r)) / 0.10f / Mathf.Max(0.15f, r); normal[v] = new Vector3(-dr * Mathf.Cos(a) + da * Mathf.Sin(a), 0.8f, -dr * Mathf.Sin(a) - da * Mathf.Cos(a)).normalized;
                    float light = Mathf.Clamp01(-0.10f + 0.85f * wave * wave + 0.30f * r); lit[v] = Color.Lerp(Wet, Sand, light); Color dark = Color.Lerp(WetShade, SandShade, light); rg[v] = new Vector2(dark.r, dark.g); b[v] = new Vector2(dark.b, 0f);
                    if (k < Out) { int j = (i + 1) % Round, p = v, q = k * Round + j, s = p + Round, t = q + Round; foreach (int x in new[] { p, q, s, q, t, s }) { tri[n++] = x; } }
                }
            }
            var m = new Mesh { name = "Quicksand" }; m.vertices = at; m.normals = normal; m.colors = lit; m.SetUVs(0, new Vector2[at.Length]); m.SetUVs(1, rg); m.SetUVs(2, b); m.triangles = tri; m.RecalculateBounds(); return m;
        }

        public void Draw(Sim sim, Audience audience, float time, float dt)
        {
            wind.Begin(audience); for (int i = 0; i < pits.Length; i++) { Quicksand(pits[i], sim, sim.sands[i], i, time, dt); } bool blows = sim.gales[0].on || sim.gales[1].on; if (blows) { Shell(sim, sim.gales[0], 0, time); Shell(sim, sim.gales[1], 1, time); airMesh.vertices = airAt; airMesh.colors = airLit; } if (airView.enabled != blows) { airView.enabled = blows; } wind.End();
        }

        // ---- Quicksand ----
        void Quicksand(Pit p, Sim sim, Sand s, int index, float time, float dt)
        {
            if (p.disc.gameObject.activeSelf != s.on) { p.disc.gameObject.SetActive(s.on); p.arms.gameObject.SetActive(s.on); p.live = false; } if (!s.on) { return; }
            float r = sim.sand_radius, there = Mathf.SmoothStep(0f, 1f, s.t / Sim.SAND_GROW) * Mathf.SmoothStep(0f, 1f, (sim.sand_time - s.t) / 0.7f); Vector3 middle = s.at.ToUnity(); p.disc.position = middle; p.disc.rotation = Quaternion.Euler(0f, time * 34f, 0f); p.disc.localScale = new Vector3(r * Mathf.Max(0.01f, there), Mathf.Lerp(0.2f, 1.6f, there), r * Mathf.Max(0.01f, there));
            float ring = r * (1.02f + 0.02f * Mathf.Sin(time * 3f)) * there; wind.Flat(middle + Vector3.up * 0.07f, Vector3.right * ring, Vector3.forward * ring, team, 0.55f * there, Glow.Shockwave, 0f);

            Sim him = sim.rival; bool prey = him != null && !him.fallen && him.mired > 0.02f && new Vector2(him.x - s.at.x, him.z - s.at.z).magnitude < r + 0.3f; float hold = !prey ? 0f : him.grabbed ? Mathf.SmoothStep(0.55f, 1f, him.grabT / 0.16f) : him.grabT < 0.45f ? 0f : 0.45f * him.mired;
            for (int n = 0; n < Arms; n++)
            {
                // Left alone they grow out of the sand here and there and feel about. With somebody in it they gather round his feet
                float a = n * 2.39996f + index * 1.3f + time * 0.25f, own = time * (1.1f + 0.17f * n) + n * 2.1f, far = r * (0.30f + 0.145f * (n % 5)); var idle = middle + new Vector3(Mathf.Cos(a) * far, 0f, Mathf.Sin(a) * far); Vector3 root = idle; bool grabs = prey && n < 4;
                Vector3 leg = Vector3.zero, across = Vector3.right; float reach = 0.145f; if (grabs) { int side = n % 2; Bone shin = him.bones[Sim.B_LEGS + side * 3 + 1]; Vector3 knee = shin.a.ToUnity(), foot = shin.b.ToUnity(); leg = n < 2 ? Vector3.Lerp(foot, knee, 0.72f) : Vector3.Lerp(knee, him.bones[Sim.B_LEGS + side * 3].a.ToUnity(), 0.38f); reach = n < 2 ? 0.145f : 0.175f; float round = him.yaw * Mathf.Deg2Rad + (side == 0 ? 0f : Mathf.PI) + (n < 2 ? 0.5f : -0.6f); across = new Vector3(Mathf.Cos(round), 0f, -Mathf.Sin(round)); root = new Vector3(foot.x, 0f, foot.z) + across * (0.62f + 0.10f * n); }
                if (!p.live) { p.roots[n] = root; } p.roots[n] = Vector3.Lerp(p.roots[n], root, 1f - Mathf.Exp(-(grabs ? 13f : 4f) * dt)); float tall = (0.85f + 0.22f * Mathf.Sin(own)) * there * (prey ? 1.2f : 1f);
                Vector3 wave = p.roots[n] + new Vector3(0.32f * Mathf.Sin(own * 1.3f), tall, 0.32f * Mathf.Cos(own * 0.9f)), hand = grabs ? Vector3.Lerp(wave, leg + across * (reach - 0.03f), hold) : wave; if (!p.live) { p.hands[n] = hand; } p.hands[n] = Vector3.Lerp(p.hands[n], hand, 1f - Mathf.Exp(-(hold > 0.5f ? 30f : 11f) * dt));
                Arm(p, n, p.roots[n], p.hands[n], leg, across, reach, grabs ? hold : 0f, there, own);
            }
            p.live = true; p.mesh.vertices = p.points; p.mesh.normals = p.normals;
        }

        void Arm(Pit p, int n, Vector3 root, Vector3 hand, Vector3 leg, Vector3 across, float reach, float hold, float there, float own)
        {
            Vector3 foot = root - Vector3.up * 0.25f, bow = Vector3.Lerp(root, hand, 0.55f) + across * (0.16f + 0.10f * hold) + Vector3.up * (0.16f * (1f - hold) + 0.12f), along = (hand - bow).normalized; int first = n * (1 + Fingers); Limb(p, first, foot, bow, hand, 0.170f * there, 0.075f * there, 0.125f * there);
            Vector3 side = Vector3.Cross(along, Vector3.up); side = side.sqrMagnitude < 0.01f ? Vector3.right : side.normalized; Vector3 flat = Vector3.Cross(side, along).normalized;
            for (int f = 0; f < Fingers; f++)
            {
                // Open, the fingers spread and wriggle. Closed, two go round the leg on either side of the hand
                float spread = (f - 1.5f) / 1.5f; Vector3 openMid = hand + (along + side * (spread * 0.75f)).normalized * 0.19f + flat * 0.03f, openTip = openMid + (along * 0.8f + side * (spread * 0.55f) - flat * (0.5f + 0.35f * Mathf.Sin(own * 3f + f))).normalized * 0.16f; Vector3 lift = Vector3.up * (0.085f * (f / 2) - 0.045f), round = Vector3.Cross(Vector3.up, across) * (f % 2 == 0 ? 1f : -1f);
                Vector3 shutMid = leg + round * reach + across * 0.02f + lift, shutTip = leg - across * (reach - 0.02f) + round * 0.03f + lift; Limb(p, first + 1 + f, hand, Vector3.Lerp(openMid, shutMid, hold), Vector3.Lerp(openTip, shutTip, hold), 0.058f * there, 0.050f * there, 0.034f * there);
            }
        }

        // A bent tube from a to c, bulging towards b
        void Limb(Pit p, int n, Vector3 a, Vector3 b, Vector3 c, float thick, float middle, float end)
        {
            Vector3 mid = b * 2f - (a + c) * 0.5f, side = Vector3.zero; for (int k = 0; k <= Rings; k++)
            {
                float u = k / (float)Rings, w = 1f - u; Vector3 at = a * (w * w) + mid * (2f * w * u) + c * (u * u), way = ((mid - a) * w + (c - mid) * u).normalized; if (k == 0) { side = Vector3.Cross(way, Mathf.Abs(way.y) > 0.8f ? Vector3.right : Vector3.up).normalized; } side = Vector3.ProjectOnPlane(side, way).normalized; Vector3 over = Vector3.Cross(side, way);
                float r = u < 0.5f ? Mathf.Lerp(thick, middle, u * 2f) : Mathf.Lerp(middle, end, u * 2f - 1f); if (k == Rings) { r *= 0.40f; } int v = (n * (Rings + 1) + k) * Sides; for (int e = 0; e < Sides; e++) { float q = e * Mathf.PI * 2f / Sides; Vector3 out_ = side * Mathf.Cos(q) + over * Mathf.Sin(q); p.points[v + e] = at + out_ * r; p.normals[v + e] = out_; }
            }
        }

        // ---- The air shield ----
        // Everything lies on a dome: side = from one side over to the other, over = from the ground in front, up and across the top to the open end. Both in degrees
        const int Gusts = 18, Long = 14, VeilX = 18, VeilY = 7, Edge = 26; const float Rim = 103f; const int Each = Gusts * (Long + 1) * 2 + (VeilX + 1) * (VeilY + 1) + 2 * (Edge + 1) * 2;
        readonly Vector3[] airAt = new Vector3[Each * 2]; readonly Color[] airLit = new Color[Each * 2]; Mesh airMesh; MeshRenderer airView;

        void BuildAir(ArtSet art, Transform parent)
        {
            var uv = new Vector2[Each * 2]; var tri = new System.Collections.Generic.List<int>(); int v = 0; for (int g = 0; g < 2; g++)
            {
                for (int n = 0; n < Gusts; n++) { Band(Long); } for (int y = 0; y <= VeilY; y++) { for (int x = 0; x <= VeilX; x++) { if (x < VeilX && y < VeilY) { int p = v, q = v + 1, r = v + VeilX + 1; tri.AddRange(new[] { p, r, q, q, r, r + 1 }); } uv[v++] = new Vector2(0f, 0.5f); } } Band(Edge); Band(Edge);
            }
            airMesh = new Mesh { name = "Air shield" }; airMesh.MarkDynamic(); airMesh.vertices = airAt; airMesh.colors = airLit; airMesh.SetUVs(0, uv); airMesh.SetUVs(1, new Vector2[uv.Length]); airMesh.triangles = tri.ToArray(); airMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            airView = Convert.Piece("Air shield", airMesh, art.effects, parent).GetComponent<MeshRenderer>(); airView.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; airView.enabled = false;
            void Band(int steps) { for (int k = 0; k <= steps; k++) { if (k < steps) { tri.AddRange(new[] { v, v + 1, v + 2, v + 2, v + 1, v + 3 }); } uv[v++] = new Vector2(0f, 0f); uv[v++] = new Vector2(0f, 1f); } }
        }

        void Shell(Sim sim, Gale g, int index, float time)
        {
            int v = index * Each; if (!g.on) { System.Array.Clear(airLit, v, Each); return; }
            float grow = Mathf.SmoothStep(0f, 1f, g.t / Sim.GALE_GROW), r = sim.gale_radius * (0.6f + 0.4f * grow), left = Mathf.Clamp01(g.left / sim.gale_health), last = sim.gale_time - g.t, hit = Mathf.Clamp01(1f - g.hitT / 0.3f), strong = (0.50f + 0.50f * left) * grow * (last < 1.5f ? 0.55f + 0.35f * Mathf.Sin(time * 22f) : 1f), pace = 1f + 0.8f * (1f - left); Vector3 at = g.at.ToUnity(); Quaternion turn = Quaternion.Euler(0f, g.yaw, 0f); Color c = Color.Lerp(air, Color.white, hit * 0.6f);
            for (int n = 0; n < Gusts; n++)
            {
                // Each gust comes round one side, runs over the front and dies away on the other
                float way = n % 3 == 1 ? -1f : 1f, over = Mathf.Lerp(5f, 97f, (n * 7 % Gusts + 0.5f) / Gusts), go = Mathf.Repeat(time * pace * (0.42f + 0.05f * (n % 5)) + n * 0.391f, 1f), length = 62f + 12f * (n % 4), head = -92f + go * (184f + length); for (int k = 0; k <= Long; k++)
                {
                    float u = k / (float)Long, a = head - length * (1f - u), there = Mathf.Clamp01((90f - Mathf.Abs(a)) / 26f), wide = (3.6f + 1.2f * (n % 3)) * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 1.6f)) * (1f + 0.5f * hit), sway = over + 3.5f * Mathf.Sin(a * 0.045f + n + time * 0.8f); Set(a * way, sway - wide, strong * there * (0.12f + 0.62f * u)); Set(a * way, sway + wide, strong * there * (0.12f + 0.62f * u));
                }
            }
            for (int y = 0; y <= VeilY; y++) { for (int x = 0; x <= VeilX; x++) { float a = Mathf.Lerp(-88f, 88f, x / (float)VeilX), o = Rim * y / VeilY; Set(a, o, strong * (0.13f + 0.10f * Mathf.Pow(Mathf.Abs(a) / 88f, 3f) + 0.05f * Mathf.Sin(time * 2.6f + a * 0.05f + o * 0.07f) + 0.35f * hit)); } }
            for (int k = 0; k <= Edge; k++) { float a = Mathf.Lerp(-89f, 89f, k / (float)Edge), wave = 1.4f * Mathf.Sin(time * 5f + a * 0.12f); Set(a, Rim - 8f + wave, strong); Set(a, Rim + wave, strong); }
            for (int k = 0; k <= Edge; k++) { float a = Mathf.Lerp(-89f, 89f, k / (float)Edge); Set(a, 4.5f, 0.75f * strong); Set(a, 0.8f, 0.75f * strong); }
            if (enemy) { wind.Flat(at + Vector3.up * 0.06f, turn * Vector3.right * r, turn * Vector3.forward * r, team, 0.45f * strong, Glow.Shockwave, 0f); } if (hit > 0f) { Vector3 spot = g.hit.ToUnity(); wind.Billboard(spot, 0.5f + 1.1f * (1f - hit), Color.white, hit, Glow.Shockwave); wind.Billboard(spot, 0.8f, c, hit, Glow.Flash, time); }

            void Set(float a, float o, float light) { a *= Mathf.Deg2Rad; o *= Mathf.Deg2Rad; airAt[v] = at + turn * new Vector3(Mathf.Sin(a), Mathf.Cos(a) * Mathf.Sin(o), Mathf.Cos(a) * Mathf.Cos(o)) * r; c.a = Mathf.Clamp01(light); airLit[v++] = c; }
        }

        /// <summary>Where it would stand if she cast it now. The arrow points to the closed side.</summary>
        public static void Preview(GlowSheet glow, Vector3 at, float yaw, float r, Color c, float strong)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f); for (int arch = 0; arch < 3; arch++) { float lean = arch * 0.42f - 0.22f, wide = Mathf.Sqrt(1f - lean * lean); Vector3 was = Vector3.zero; for (int k = 0; k <= 12; k++) { float e = k / 12f * Mathf.PI; Vector3 next = at + turn * new Vector3(Mathf.Cos(e) * wide, Mathf.Sin(e) * wide, lean) * r; if (k > 0) { glow.Beam(was, next, arch == 0 ? 0.11f : 0.07f, c, arch == 0 ? 0.95f : 0.6f, 0f); } was = next; } }
            Vector3 tip = at + turn * Vector3.forward * (r + 0.9f) + Vector3.up * 0.08f; for (int s = -1; s <= 1; s += 2) { glow.Streak(tip, tip + turn * new Vector3(s * 0.7f, 0f, -0.8f), 0.13f, c, 1f); }
        }
    }
}
