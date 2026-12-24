using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>One team's bow and arrows. The bow is built from its curve, so it bends as the string comes back.</summary>
    public class BowView : MonoBehaviour
    {
        const float Half = 0.68f, ArrowLength = 0.92f; const int Rings = 45, Sides = 8;
        static readonly Color Wood = new Color32(0x7A, 0x3E, 0x34, 255), WoodShade = new Color32(0x45, 0x1E, 0x3A, 255), Gold = new Color32(0xF2, 0xBE, 0x5A, 255), GoldShade = new Color32(0xA8, 0x62, 0x3E, 255);
        static readonly Color Pale = new Color32(0xFF, 0xF2, 0xDC, 255), PaleShade = new Color32(0xB9, 0xA2, 0xC0, 255), Steel = new Color32(0xDD, 0xEC, 0xFA, 255), SteelShade = new Color32(0x86, 0x90, 0xC4, 255);
        static readonly Color Perfect = new Color(1f, 0.84f, 0.32f);

        ArtSet art; Transform bow, nocked; readonly Transform[] cord = new Transform[2]; Transform[] flying; Mesh shape; Vector3[] points, normals; float bent = -1f; GlowSheet glow; Material bowSkin; Vector3 lastNock; bool wasReady; int[] seen; Vector3[] beside; int beams = -1; float beamAge = 9f; Vector3 beamA, beamB;

        public void Build(ArtSet art)
        {
            this.art = art; glow = new GlowSheet("Arrow glow", art, transform, 100); bowSkin = new Material(art.prop); shape = new Mesh { name = "Bow" }; shape.MarkDynamic(); points = new Vector3[(Rings + 2) * Sides]; normals = new Vector3[points.Length]; Paint(); Bend(0f);
            bow = Convert.Piece("Bow", shape, bowSkin, transform); Mesh string_ = Stick(new[] { 0f, 1f }, new[] { 0.0035f, 0.0035f }, Pale, PaleShade); for (int i = 0; i < 2; i++) { cord[i] = Convert.Piece("Bowstring", string_, art.stone, transform); }
            Mesh arrow = ArrowMesh(); nocked = Convert.Piece("Arrow on the string", arrow, art.prop, transform); nocked.gameObject.SetActive(false);
            flying = new Transform[24]; for (int i = 0; i < flying.Length; i++) { flying[i] = Convert.Piece("Arrow", arrow, art.prop, transform); flying[i].gameObject.SetActive(false); }
            seen = new int[flying.Length]; beside = new Vector3[flying.Length];
        }

        /// <param name="back">his torso. The bow rides there while he holds the sword</param>
        public void Draw(Sim sim, Transform eye, Transform back, float dt)
        {
            bool held = sim.weapon == Sim.BOW; Vector3 at, along, up;
            if (held) { at = sim.bowGrip.ToUnity(); along = sim.bowAhead.ToUnity(); up = sim.bowUp.ToUnity(); }
            else { at = back.TransformPoint(-0.02f, -0.185f, 0.30f); along = back.TransformDirection(new Vector3(0f, -1f, 0f)); up = back.TransformDirection(new Vector3(-0.55f, 0f, 0.84f)); }
            Vector3 nock = held ? sim.nock.ToUnity() : at - along * 0.12f; Bend(held ? sim.BowBent() : 0f); bow.SetPositionAndRotation(at, Quaternion.LookRotation(along, up));
            Vector3 tip = Curve(1f, bent, out _); for (int i = 0; i < 2; i++) { Vector3 end = bow.TransformPoint(0f, i == 0 ? tip.y : -tip.y, tip.z); cord[i].SetPositionAndRotation(end, Quaternion.LookRotation(nock - end, along)); cord[i].localScale = new Vector3(1f, 1f, (nock - end).magnitude); }
            bool ready = held && (sim.strung > 0.55f || sim.bowArrow > 0.5f); if (nocked.gameObject.activeSelf != ready) { nocked.gameObject.SetActive(ready); }
            Vector3 rest = at + up * 0.03f, way = (rest - nock).normalized; if (ready) { nocked.SetPositionAndRotation(nock, Quaternion.LookRotation(way, up)); }
            glow.Begin(eye); Shine(sim, ready, nock, way); for (int i = 0; i < flying.Length; i++) { Fly(sim, i); } Light(sim, wasReady ? lastNock + (at - lastNock) * 0.9f : at, dt); glow.End(); lastNock = nock; wasReady = ready;
        }

        // The bow warms up as it is drawn and flares in the sweet spot
        void Shine(Sim sim, bool ready, Vector3 nock, Vector3 way)
        {
            float k = sim.Drawn(); bool sweet = sim.Sweet(); bowSkin.SetFloat("_Glow", sweet ? 0.75f : 0f); bowSkin.SetColor("_GlowColour", Perfect); if (!ready || k <= 0f) { return; }
            Vector3 head = nock + way * (ArrowLength + 0.02f); Color c = sweet ? Perfect : Color.Lerp(art.slash, Color.white, 0.35f); float size = sweet ? 0.13f : 0.03f + 0.05f * k * k;
            glow.Billboard(head, size, c, sweet ? 0.9f : 0.55f * k, Glow.Flash, Time.time * 3f); if (sweet) { glow.Streak(nock, head, 0.05f, Perfect, 0.8f); }
        }

        // A perfect shot: white light from the bow to whatever it struck, all at once. It thins out and is gone in half a second.
        void Light(Sim sim, Vector3 from, float dt)
        {
            if (beams != sim.beams) { if (beams >= 0) { beamAge = 0f; beamA = from; beamB = sim.beamTo.ToUnity(); } beams = sim.beams; } else { beamAge += dt; }
            const float Lasts = 0.50f; if (beamAge > Lasts) { return; }
            float t = beamAge / Lasts, thin = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.78f), burst = Mathf.Clamp01(1f - beamAge / 0.16f); var cold = new Color(0.78f, 0.92f, 1f); Vector3 line = beamB - beamA, way = line.normalized;
            glow.Beam(beamA, beamB, 0.08f + 0.62f * thin * thin, cold, 0.60f * thin, t); glow.Beam(beamA, beamB, 0.02f + 0.36f * thin, Color.white, Mathf.Min(1f, thin * 2.5f), t + 0.37f);
            Vector3 a = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, b = Vector3.Cross(way, a); float open = 1f - (1f - t) * (1f - t) * (1f - t);
            for (int i = 0; i < 2; i++) { float r = (0.12f + 0.30f * open) * (1f - 0.3f * i); glow.Flat(beamA + way * (0.6f + 1.6f * i), a * r, b * r, Color.white, 0.5f * (1f - t) * (1f - t) * (1f - t), Glow.Shockwave, i * 2f); } // rings it leaves around itself
            glow.Billboard(beamA, 0.34f, cold, 0.6f * thin, Glow.Soft);
            glow.Billboard(beamB, 0.30f + 0.25f * burst, Color.white, Mathf.Clamp01(burst * 1.5f), Glow.Flash, 1.1f); glow.Billboard(beamB, 0.8f, cold, 0.7f * thin, Glow.Soft);
            float far = line.magnitude; for (int i = 0; i < 22; i++) // motes drifting out of it
            {
                float w = i * 2.399f, along = (i + 0.5f) / 22f; Vector3 out_ = a * Mathf.Cos(w) + b * Mathf.Sin(w), p = beamA + line * (along * along) + out_ * (0.06f + 0.55f * open * (0.4f + 0.6f * Mathf.Repeat(i * 0.618f, 1f)));
                glow.Streak(p - way * 0.14f, p + way * 0.14f, 0.016f, Color.white, (1f - t) * 0.9f); if (far < 0.5f) { break; }
            }
        }

        void Fly(Sim sim, int i)
        {
            Arrow a = sim.arrows[i]; if (flying[i].gameObject.activeSelf != a.on) { flying[i].gameObject.SetActive(a.on); } if (!a.on) { return; }
            Vector3 at = Vector3.Lerp(a.was.ToUnity(), a.at.ToUnity(), sim.alpha), way = a.v.ToUnity().normalized;
            // The rules shoot from his chest. What you see leaves the string and closes in on that line, so it meets it right where he aimed.
            if (seen[i] != a.id) { seen[i] = a.id; beside[i] = a.far > 2f && wasReady ? lastNock - (a.start.ToUnity() - way * (ArrowLength - 0.03f)) : Vector3.zero; }
            if (!a.stuck && a.far > 2f) { float left = 1f - (at - a.start.ToUnity()).magnitude / a.far; if (left > 0f) { at += beside[i] * left; way = (way - beside[i] / a.far).normalized; } }
            float quiver = a.stuck ? Mathf.Exp(-a.age * 7f) * Mathf.Sin(a.age * 95f) * 5f : 0f;
            Quaternion look = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.98f ? Vector3.forward : Vector3.up) * Quaternion.Euler(quiver, 0f, a.stuck ? a.id * 40f : a.age * 900f); flying[i].SetPositionAndRotation(at - look * Vector3.forward * (ArrowLength - 0.03f), look);
            if (a.stuck) { flying[i].localScale = Vector3.one * Mathf.Clamp01((12f - a.age) * 2f); return; } flying[i].localScale = Vector3.one;
            float tail = Mathf.Min(a.age, a.perfect ? 0.10f : 0.05f); Vector3 from = at - a.v.ToUnity() * tail; Color c = a.perfect ? Perfect : art.slash;
            glow.Streak(from, at, a.perfect ? 0.075f : 0.018f + 0.022f * a.power, c, a.perfect ? 0.95f : 0.35f + 0.35f * a.power); if (a.perfect) { glow.Streak(from, at, 0.025f, Color.white, 1f); glow.Billboard(at, 0.30f, Perfect, 0.9f, Glow.Soft); }
        }

        // ---- The bow's shape ----
        // From the grip (0) to a tip (1 or -1). z is toward the target; the limbs sweep back and the tips curl forward. bend = how far it is drawn.
        static Vector3 Curve(float s, float bend, out float thick)
        {
            float a = Mathf.Abs(s), curl = Mathf.SmoothStep(0f, 1f, (a - 0.70f) / 0.30f); thick = Mathf.Lerp(1f, 0.42f, a);
            return new Vector3(0f, s * Half * (1f - 0.13f * bend * a), 0.02f - 0.30f * Mathf.Pow(a, 1.7f) * (1f + 0.75f * bend) + 0.10f * curl * curl * (1f - 0.5f * bend));
        }

        void Bend(float bend)
        {
            if (Mathf.Abs(bend - bent) < 0.004f) { return; } bent = bend; int n = 0;
            for (int r = -1; r <= Rings; r++)
            {
                float s = Mathf.Clamp(r, 0, Rings - 1) * 2f / (Rings - 1) - 1f; bool cap = r < 0 || r == Rings; Vector3 at = Curve(s, bend, out float thick), ahead = (Curve(Mathf.Min(1f, s + 0.02f), bend, out _) - Curve(Mathf.Max(-1f, s - 0.02f), bend, out _)).normalized, face = Vector3.Cross(Vector3.right, ahead).normalized;
                float a = Mathf.Abs(s), wide = a < 0.13f ? 0.021f : 0.030f * thick, deep = a < 0.13f ? 0.024f : 0.017f * thick; if (Band(a)) { wide *= 1.22f; deep *= 1.3f; } if (cap) { wide = deep = 0f; }
                for (int k = 0; k < Sides; k++, n++) { float w = k * Mathf.PI * 2f / Sides; Vector3 o = Vector3.right * (Mathf.Cos(w) * wide) + face * (Mathf.Sin(w) * deep); points[n] = at + o; normals[n] = cap ? ahead * Mathf.Sign(s) : (Vector3.right * (Mathf.Cos(w) / wide) + face * (Mathf.Sin(w) / deep)).normalized; }
            }
            shape.vertices = points; shape.normals = normals; shape.RecalculateBounds();
        }

        static bool Band(float a) => a > 0.13f && a < 0.185f || a > 0.50f && a < 0.56f || a > 0.93f;

        void Paint()
        {
            int count = points.Length; var lit = new Color[count]; var rg = new Vector2[count]; var b = new Vector2[count]; var triangles = new List<int>();
            for (int r = -1, n = 0; r <= Rings; r++)
            {
                float a = Mathf.Abs(Mathf.Clamp(r, 0, Rings - 1) * 2f / (Rings - 1) - 1f); Color c = a < 0.13f ? art.cloth : Band(a) ? Gold : Wood, d = a < 0.13f ? art.clothShade : Band(a) ? GoldShade : WoodShade;
                for (int k = 0; k < Sides; k++, n++) { lit[n] = c; rg[n] = new Vector2(d.r, d.g); b[n] = new Vector2(d.b, 0f); if (r < Rings) { int up = n + Sides, next = n - k + (k + 1) % Sides, over = next + Sides; triangles.AddRange(new[] { n, up, next, next, up, over }); } }
            }
            shape.vertices = points; shape.normals = normals; shape.colors = lit; shape.SetUVs(0, new Vector2[count]); shape.SetUVs(1, rg); shape.SetUVs(2, b); shape.triangles = triangles.ToArray();
        }

        // ---- Arrows ----
        // A round stick along z with these widths at these places
        static Mesh Stick(float[] at, float[] wide, Color lit, Color shade) { var m = new Builder(); m.Round(at, wide, lit, shade); return m.Done("Stick"); }

        Mesh ArrowMesh()
        {
            var m = new Builder(); m.Round(new[] { 0f, 0.001f, 0.015f, ArrowLength - 0.05f }, new[] { 0f, 0.010f, 0.007f, 0.007f }, Pale, PaleShade); m.Round(new[] { ArrowLength - 0.075f, ArrowLength - 0.05f, ArrowLength + 0.03f }, new[] { 0.007f, 0.019f, 0f }, Steel, SteelShade);
            for (int i = 0; i < 3; i++) { m.Vane(i * 120f, 0.03f, 0.16f, 0.036f, art.cloth, art.clothShade); } return m.Done("Arrow");
        }

        class Builder
        {
            readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>(); readonly List<Color> lit = new List<Color>(); readonly List<Vector2> rg = new List<Vector2>(), b = new List<Vector2>(); readonly List<int> triangles = new List<int>();
            int Add(Vector3 p, Vector3 n, Color c, Color d) { at.Add(p); normal.Add(n); lit.Add(c); rg.Add(new Vector2(d.r, d.g)); b.Add(new Vector2(d.b, 0f)); return at.Count - 1; }

            public void Round(float[] z, float[] wide, Color c, Color d)
            {
                const int Sides = 6; for (int i = 0; i + 1 < z.Length; i++) { for (int k = 0; k < Sides; k++) { Vector3 A = Turn(k), B = Turn(k + 1); int p = Add(A * wide[i] + Vector3.forward * z[i], A, c, d), q = Add(B * wide[i] + Vector3.forward * z[i], B, c, d), r = Add(A * wide[i + 1] + Vector3.forward * z[i + 1], A, c, d), s = Add(B * wide[i + 1] + Vector3.forward * z[i + 1], B, c, d); triangles.AddRange(new[] { p, q, r, q, s, r }); } }
                Vector3 Turn(int k) { float w = k * Mathf.PI * 2f / Sides; return new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f); }
            }

            // A feather, seen from both sides
            public void Vane(float turn, float from, float to, float high, Color c, Color d)
            {
                float w = turn * Mathf.Deg2Rad; Vector3 out_ = new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f), side = new Vector3(-out_.y, out_.x, 0f), root = out_ * 0.005f, top = out_ * high;
                for (int f = 0; f < 2; f++) { Vector3 n = f == 0 ? side : -side; int p = Add(root + Vector3.forward * from, n, c, d), q = Add(top + Vector3.forward * (from - 0.015f), n, c, d), r = Add(top + Vector3.forward * (to - 0.06f), n, c, d), s = Add(root + Vector3.forward * to, n, c, d); if (f == 0) { triangles.AddRange(new[] { p, r, q, p, s, r }); } else { triangles.AddRange(new[] { p, q, r, p, r, s }); } }
            }

            public Mesh Done(string name) { var m = new Mesh { name = name }; m.vertices = at.ToArray(); m.normals = normal.ToArray(); m.colors = lit.ToArray(); m.SetUVs(0, new Vector2[at.Count]); m.SetUVs(1, rg.ToArray()); m.SetUVs(2, b.ToArray()); m.triangles = triangles.ToArray(); m.RecalculateBounds(); return m; }
        }
    }
}
