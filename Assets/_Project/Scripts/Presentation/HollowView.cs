using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// The inside of the spirit tree: a hollow of dark twisted wood with light running up the grain. It hangs far below the arena, and only the mage who is in there sees it.
    /// It stands still, because what matters in here are the dots. They belong to the screen: see DuelHud.
    /// </summary>
    class HollowView
    {
        const int Rings = 26, Sides = 40; const float Long = 26f;
        static readonly Color Ridge = new Color32(0x3A, 0x8F, 0xA0, 255), Groove = new Color32(0x12, 0x33, 0x52, 255), RidgeShade = new Color32(0x1C, 0x4A, 0x70, 255), GrooveShade = new Color32(0x0C, 0x18, 0x38, 255);
        static readonly Color Spirit = new Color(0.55f, 0.95f, 1f), Rich = new Color(1f, 0.90f, 0.42f);
        readonly Transform wood; readonly Vector3 middle; int layer = -1, last; float beat = 9f;

        public HollowView(ArtSet art, Transform parent, int side)
        {
            middle = Sim.Hollow(side).ToUnity(); var skin = new Material(art.prop) { name = "Heartwood" }; skin.SetFloat("_Outline", 0f); skin.SetFloat("_Rim", 0f); skin.SetFloat("_Glow", 0.22f); skin.SetColor("_GlowColour", new Color(0.10f, 0.30f, 0.45f));
            wood = Convert.Piece("Inside the tree", Tunnel(), skin, parent); wood.position = middle; wood.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; wood.gameObject.SetActive(false);
        }

        static Vector3 Wall(float a, float z)
        {
            float fold = Mathf.Sin(a * 7f + z * 0.42f) * 0.26f + Mathf.Sin(a * 3f - z * 0.23f) * 0.30f, r = 3.6f - 1.5f * Mathf.Clamp01(z / Long) + 0.35f * Mathf.Sin(z * 0.8f) + fold; return new Vector3(Mathf.Cos(a) * r * 1.25f, Mathf.Sin(a) * r, z - 3f);
        }

        static Mesh Tunnel()
        {
            var at = new Vector3[(Rings + 1) * Sides]; var normal = new Vector3[at.Length]; var lit = new Color[at.Length]; var rg = new Vector2[at.Length]; var b = new Vector2[at.Length]; var tri = new System.Collections.Generic.List<int>();
            for (int k = 0; k <= Rings; k++)
            {
                for (int e = 0; e < Sides; e++)
                {
                    float z = Long * k / Rings, a = e * Mathf.PI * 2f / Sides, up = Mathf.Clamp01(0.5f - 0.5f * Mathf.Sin(a * 7f + z * 0.42f)), deep = Mathf.Clamp01(z / Long); int v = k * Sides + e; at[v] = Wall(a, z); normal[v] = new Vector3(-Mathf.Cos(a), -Mathf.Sin(a), -0.35f).normalized;
                    lit[v] = Color.Lerp(Color.Lerp(Groove, Ridge, up * up), Spirit, 0.55f * deep * deep); Color dark = Color.Lerp(Color.Lerp(GrooveShade, RidgeShade, up), Spirit, 0.40f * deep * deep); rg[v] = new Vector2(dark.r, dark.g); b[v] = new Vector2(dark.b, 0f);
                    if (k < Rings) { int f = (e + 1) % Sides, p = v, q = k * Sides + f, s = p + Sides, t = q + Sides; tri.AddRange(new[] { p, s, q, q, s, t }); }
                }
            }
            var m = new Mesh { name = "Inside the tree" }; m.vertices = at; m.normals = normal; m.colors = lit; m.SetUVs(0, new Vector2[at.Length]); m.SetUVs(1, rg); m.SetUVs(2, b); m.triangles = tri.ToArray(); m.RecalculateBounds(); return m;
        }

        public void Draw(Sim sim, GlowSheet glow, Viewer her, float time, float dt)
        {
            bool on = her != null && sim.Inside(); if (wood.gameObject.activeSelf != on) { wood.gameObject.SetActive(on); } if (!on) { return; } if (layer != Audience.Only(her.index)) { layer = Audience.Only(her.index); Audience.Put(wood, layer); }
            glow.For(her.Bit); beat += dt; if (sim.dotNext != last) { if (sim.dotNext > last && sim.dots[sim.dotNext - 1].grade > Sim.NOTHIT) { beat = 0f; } last = sim.dotNext; } float pulse = Mathf.Exp(-beat * 5f), far = sim.dotCount > 0 ? sim.dotNext / (float)sim.dotCount : 0f;
            // The light at the far end grows with every dot
            Vector3 end = middle + new Vector3(0f, 0f, Long - 5f); glow.Billboard(end, 5.5f + 2.5f * pulse, Spirit, 0.75f, Glow.Soft); glow.Billboard(end, 2.2f + 1.6f * far + 1.2f * pulse, Color.white, 0.62f, Glow.Soft); glow.Billboard(end, 3.4f + 1.5f * pulse, Rich, 0.35f + 0.5f * far, Glow.Flash, time * 0.3f);
            // Sap runs up the grain
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, u = Mathf.Repeat(time * (0.10f + 0.03f * (i % 4)) + i * 0.37f, 1f), z = 3.5f + u * (Long - 7f); Vector3 p = Wall(a, z), q = Wall(a + 0.02f, z + 1.6f); p.x *= 0.95f; p.y *= 0.95f; q.x *= 0.95f; q.y *= 0.95f;
                glow.Streak(middle + p, middle + q, 0.06f + 0.05f * pulse, i % 5 == 0 ? Rich : Spirit, Mathf.Sin(u * Mathf.PI) * (0.6f + 0.4f * pulse));
            }
            glow.ForAll();
        }
    }
}
