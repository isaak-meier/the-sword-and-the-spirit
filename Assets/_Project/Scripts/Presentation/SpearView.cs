using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>One team's spear: in his hands, spinning, standing in whatever it was thrown at, and coming back to him out of light.</summary>
    public class SpearView : MonoBehaviour
    {
        const float Tip = Sim.SPEAR_TIP, Butt = Sim.SPEAR_BUTT, Forming = 0.28f, Leaving = 0.35f;
        static readonly Color Wood = new Color32(0x7A, 0x3E, 0x34, 255), WoodShade = new Color32(0x45, 0x1E, 0x3A, 255), Gold = new Color32(0xF2, 0xBE, 0x5A, 255), GoldShade = new Color32(0xA8, 0x62, 0x3E, 255);
        static readonly Color Steel = new Color32(0xAE, 0xC0, 0xDC, 255), SteelShade = new Color32(0x62, 0x6A, 0xA0, 255), Edge = new Color32(0xF6, 0xFB, 0xFF, 255), EdgeShade = new Color32(0xA6, 0xB0, 0xDA, 255);
        static readonly Color Light = new Color(0.78f, 0.92f, 1f);

        ArtSet art; Transform spear; Material skin; GlowSheet glow; ClothRibbon tassel; float shown = 9f; bool held;
        const int Arc = 26; readonly Vector3[] points = new Vector3[(Arc + 1) * 4]; readonly Color[] colours = new Color[(Arc + 1) * 4]; Mesh arcs; MeshRenderer arcView;

        public void Build(ArtSet art)
        {
            this.art = art; skin = new Material(art.prop); glow = new GlowSheet("Spear glow", art, transform, 90); spear = Convert.Piece("Spear", Shape(), skin, transform); spear.gameObject.SetActive(false);
            tassel = new ClothRibbon("Spear tassel", art, transform, 5, 0.075f, 0.030f, 0.055f, false, 2.3f); MakeArcs();
        }

        public void Draw(Sim sim, Transform eye, float dt)
        {
            glow.Begin(eye); bool here = sim.weapon == Sim.SPEAR && sim.SpearHere() > 0f; if (here && !held) { shown = 0f; } held = here; shown += dt;
            bool stuck = !here && sim.spearAway > 0f && sim.spearStuck; bool seen = here || stuck; if (spear.gameObject.activeSelf != seen) { spear.gameObject.SetActive(seen); }
            float lit = 0f; bool spins = false;
            if (here)
            {
                Bone b = sim.bones[Sim.B_BLADE]; Vector3 at = b.a.ToUnity(), way = (b.b.ToUnity() - at).normalized; spear.SetPositionAndRotation(at, Quaternion.LookRotation(way, b.up.ToUnity())); spear.localScale = Vector3.one;
                Vector3 tip = at + way * Tip, butt = at - way * Butt; lit = Mathf.Clamp01(1f - shown / Forming); if (lit > 0f) { Vector3 mid = (tip + butt) * 0.5f, half = (tip - butt) * (0.5f * Mathf.SmoothStep(0.2f, 1f, shown / Forming * 1.6f)); glow.Beam(mid - half, mid + half, 0.05f + 0.30f * lit * lit, Light, 0.8f * lit, 0.3f); }
                if (sim.spinning > 0.05f) { spins = true; Spin(sim, at + way * ((Tip - Butt) * 0.5f), (Tip + Butt) * 0.5f, way); }
                if (sim.cocking) { float k = Mathf.Clamp01(sim.cockT / Mathf.Max(0.05f, sim.throw_windup)); lit = Mathf.Max(lit, 0.55f * k); glow.Billboard(tip, 0.06f + 0.08f * k, Color.white, 0.9f * k, Glow.Flash, Time.time * 3f); glow.Streak(butt, tip, 0.05f + 0.04f * k, Light, 0.5f * k); }
            }
            else if (stuck)
            {
                Vector3 way = sim.spearWay.ToUnity(), at = sim.SpearSpot().ToUnity(); float since = sim.spear_back - sim.spearAway, quiver = Mathf.Exp(-since * 6f) * Mathf.Sin(since * 80f) * 4f, left = Mathf.Clamp01(sim.spearAway / Leaving);
                Quaternion look = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.98f ? Vector3.forward : Vector3.up) * Quaternion.Euler(quiver, 0f, 0f); spear.SetPositionAndRotation(at - look * Vector3.forward * (Tip - 0.24f), look); spear.localScale = new Vector3(left, left, 1f); lit = Mathf.Max(1f - left, Mathf.Clamp01(1f - since / 0.3f));
                if (left < 1f) { glow.Streak(spear.position - way * Butt, spear.position + way * Tip, 0.22f * left + 0.02f, Light, 0.8f * left); }
            }
            if (sim.weapon == Sim.SPEAR && sim.spearAway > 0f && sim.spearAway < 0.6f) { Gather(sim); }
            skin.SetFloat("_Glow", Mathf.Max(lit, Struck(sim))); skin.SetColor("_GlowColour", lit > 0.05f ? Light : sim.freeze > 0.12f ? new Color(1f, 0.90f, 0.45f) : new Color(0.75f, 0.90f, 1f));
            tassel.Show(seen); if (seen) { tassel.Update(spear.TransformPoint(0f, 0.012f, Tip - 0.42f), spear.right, spear.up, dt); }
            arcView.enabled = spins; glow.End();
        }

        static float Struck(Sim sim) => sim.Fighting() ? Mathf.Clamp01(1f - sim.stopT / 0.30f) : 0f;

        // Two bright arcs chase the ends around, with a faint disc between them
        void Spin(Sim sim, Vector3 hub, float reach, Vector3 way)
        {
            float k = sim.spinning; Vector3 axis = sim.SpinWay().ToUnity(); int n = 0;
            for (int end = 0; end < 2; end++)
            {
                Vector3 arm = end == 0 ? way : -way; Color c = end == 0 ? Color.Lerp(art.slash, Color.white, 0.6f) : art.slash; c.a = k * (end == 0 ? 0.95f : 0.7f);
                for (int i = 0; i <= Arc; i++, n += 2)
                {
                    float back = i / (float)Arc; Vector3 to = Quaternion.AngleAxis(-back * 150f * sim.spinTurn, axis) * arm;
                    points[n] = hub + to * (reach * Mathf.Lerp(0.50f, 0.98f, Mathf.Pow(back, 0.62f))); points[n + 1] = hub + to * reach; colours[n] = colours[n + 1] = c;
                }
            }
            arcs.vertices = points; arcs.colors = colours; arcs.RecalculateBounds();
            Vector3 a = Vector3.Cross(axis, Vector3.up).normalized, b = Vector3.Cross(axis, a); glow.Flat(hub, a * reach * 1.05f, b * reach * 1.05f, Light, 0.16f * k, Glow.Soft, 0f);
        }

        // The same bright edge a sword cut leaves: see SlashTrail
        void MakeArcs()
        {
            var uv = new Vector2[points.Length]; var triangles = new int[2 * Arc * 6]; int t = 0;
            for (int end = 0; end < 2; end++)
            {
                for (int i = 0; i <= Arc; i++)
                {
                    int a = (end * (Arc + 1) + i) * 2; uv[a] = new Vector2(i / (float)Arc, 0f); uv[a + 1] = new Vector2(i / (float)Arc, 1f); if (i == Arc) { break; }
                    triangles[t++] = a; triangles[t++] = a + 1; triangles[t++] = a + 2; triangles[t++] = a + 2; triangles[t++] = a + 1; triangles[t++] = a + 3;
                }
            }
            arcs = new Mesh { name = "Spin" }; arcs.MarkDynamic(); arcs.vertices = points; arcs.colors = colours; arcs.SetUVs(0, uv); arcs.SetUVs(1, new Vector2[points.Length]); arcs.triangles = triangles;
            arcView = Convert.Piece("Spin", arcs, art.effects, transform).GetComponent<MeshRenderer>(); arcView.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; arcView.enabled = false;
        }

        // Light runs in to his hands just before it returns
        void Gather(Sim sim)
        {
            float k = 1f - sim.spearAway / 0.6f; Vector3 hand = sim.bones[Sim.B_FISTS].a.ToUnity(), other = sim.bones[Sim.B_FISTS + 1].a.ToUnity(), mid = (hand + other) * 0.5f;
            for (int i = 0; i < 14; i++) { float a = i * 2.399f, h = Mathf.Repeat(i * 0.618f, 1f) * 2f - 1f; Vector3 out_ = new Vector3(Mathf.Cos(a) * Mathf.Sqrt(1f - h * h), h, Mathf.Sin(a) * Mathf.Sqrt(1f - h * h)); float run = Mathf.Repeat(k * 1.6f + i * 0.37f, 1f), far = 1.1f * (1f - run); glow.Streak(mid + out_ * far, mid + out_ * (far + 0.16f), 0.022f, Color.white, k * run); }
            glow.Billboard(mid, 0.16f + 0.22f * k, Light, 0.7f * k, Glow.Soft);
        }

        // z runs from the butt to the tip, 0 is where his right hand usually sits
        Mesh Shape()
        {
            var m = new PropBuilder(); float neck = Tip - 0.40f;
            m.Round(new[] { -Butt + 0.05f, neck }, new[] { 0.021f, 0.0195f }, Wood, WoodShade, 10);
            m.Round(new[] { -Butt - 0.03f, -Butt + 0.03f, -Butt + 0.075f, -Butt + 0.09f, -Butt + 0.09f }, new[] { 0f, 0.028f, 0.031f, 0.026f, 0f }, Gold, GoldShade, 10); // the cap at the end
            foreach (float at in new[] { -0.10f, 0.44f }) // where his hands go
            {
                m.Round(new[] { at, at, at + 0.20f, at + 0.20f }, new[] { 0f, 0.0245f, 0.0245f, 0f }, art.cloth, art.clothShade, 10);
                foreach (float end in new[] { at - 0.012f, at + 0.20f }) { m.Round(new[] { end, end, end + 0.012f, end + 0.012f }, new[] { 0f, 0.028f, 0.028f, 0f }, Gold, GoldShade, 10); }
            }
            m.Round(new[] { neck - 0.06f, neck - 0.06f, neck - 0.045f, neck + 0.03f, neck + 0.07f, neck + 0.07f }, new[] { 0f, 0.030f, 0.025f, 0.027f, 0.034f, 0f }, Gold, GoldShade, 10); // the socket
            m.Blade(new[] { neck + 0.05f, neck + 0.09f, neck + 0.14f, neck + 0.20f, neck + 0.28f, neck + 0.35f, Tip }, new[] { 0.020f, 0.038f, 0.060f, 0.064f, 0.050f, 0.028f, 0f }, new float[7], 0.014f, Steel, SteelShade, Edge, EdgeShade);
            for (int side = -1; side <= 1; side += 2) // two small hooks swept forward
            {
                m.Blade(new[] { neck + 0.030f, neck + 0.052f, neck + 0.080f, neck + 0.115f, neck + 0.155f }, new[] { 0.004f, 0.024f, 0.018f, 0.011f, 0f }, new[] { side * 0.018f, side * 0.040f, side * 0.068f, side * 0.084f, side * 0.088f }, 0.009f, Gold, GoldShade, Gold, GoldShade);
            }
            return m.Done("Spear");
        }
    }
}
