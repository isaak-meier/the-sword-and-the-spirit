using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mage's spells in the arena: the aiming circle, stars in flight, raised stones and spirits.</summary>
    public class SpellView : MonoBehaviour
    {
        Transform[] spirits, foes; Material[] foeSkin; StoneView stones; GlowSheet glow; ArtSet art;

        public void Build(ArtSet set)
        {
            art = set; glow = new GlowSheet("Spell glow", art, transform, 60);
            stones = new StoneView(art, transform); spirits = new Transform[3]; foes = new Transform[5]; foeSkin = new Material[5];
            for (int i = 0; i < spirits.Length; i++) { spirits[i] = Convert.Piece("Spirit", art.spirit, art.character, transform); }
            Mesh angry = Angry(art.spirit);
            for (int i = 0; i < foes.Length; i++) { foeSkin[i] = new Material(art.character); foes[i] = Convert.Piece("Enemy spirit", angry, foeSkin[i], transform); }
        }

        // The same little ghost, on the wrong side: red, with burning eyes
        static Mesh Angry(Mesh calm)
        {
            Mesh mesh = Object.Instantiate(calm); mesh.name = "Enemy spirit"; Color[] lit = mesh.colors; var rg = new Vector2[lit.Length]; var b = new Vector2[lit.Length];
            for (int i = 0; i < lit.Length; i++) { bool eye = lit[i].g < 0.3f; lit[i] = eye ? new Color32(0xFF, 0xE9, 0x8A, 255) : new Color32(0xF0, 0x4E, 0x5E, 255); rg[i] = eye ? new Vector2(1f, 0.80f) : new Vector2(0.52f, 0.13f); b[i] = new Vector2(eye ? 0.45f : 0.36f, 0f); }
            mesh.colors = lit; mesh.SetUVs(1, rg); mesh.SetUVs(2, b); return mesh;
        }

        public void Draw(Sim sim, Transform view, float dt)
        {
            float time = Time.time; glow.Begin(view);
            if (sim.mageMode) { DrawAim(sim, time); }
            stones.Draw(sim, glow, dt);
            for (int i = 0; i < foes.Length; i++) { DrawFoe(sim, i, time); }
            if (sim.warding && !sim.mageMode) { DrawWard(sim, view, time); }
            for (int i = 0; i < spirits.Length; i++) { DrawSpirit(sim, i, time); }
            for (int i = 0; i < sim.stars.Length; i++) { DrawStar(sim, i, time); }
            glow.End();
        }

        void DrawAim(Sim sim, float time)
        {
            float size = sim.spell == Sim.STAR ? sim.star_radius : sim.spell == Sim.STONE ? 1.15f : 0.9f, wait = sim.ready[sim.spell] / sim.SpellEvery(sim.spell);
            float strength = Mathf.Lerp(0.9f, 0.3f, wait); size *= 1f + 0.03f * Mathf.Sin(time * 4f) - 0.12f * wait;
            glow.Flat(new Vector3(sim.spotX, 0.04f, sim.spotZ), Vector3.right * size, Vector3.forward * size, art.spells[sim.spell], strength, Glow.MagicCircle, time * 0.6f);
        }

        void DrawFoe(Sim sim, int i, float time)
        {
            Foe f = sim.foes[i]; if (foes[i].gameObject.activeSelf != f.on) { foes[i].gameObject.SetActive(f.on); }
            if (!f.on) { return; }
            float wind = Mathf.Clamp01(f.wind / Sim.FOE_WIND), grow = (f.hunter ? 1.25f : 1.55f) * Mathf.SmoothStep(0f, 1f, f.age / 0.3f), tall = 1f - 0.32f * wind + (f.at.y > 0f && !f.hunter ? Mathf.Clamp(f.v.y * 0.05f, -0.12f, 0.2f) : 0.04f * Mathf.Sin(time * 7f + i));
            Vector3 at = f.at.ToUnity() + Vector3.up * 0.04f + foes[i].right * (0.03f * wind * Mathf.Sin(time * 70f));
            foes[i].localScale = new Vector3(grow / Mathf.Sqrt(tall), grow * tall, grow / Mathf.Sqrt(tall));
            foes[i].SetPositionAndRotation(at, Quaternion.Euler(f.hunter ? Mathf.Clamp(-f.v.y * 7f, -40f, 30f) : 0f, f.turn, 0f));
            foeSkin[i].SetFloat("_Glow", f.hurt < 0.10f ? 1f : wind > 0f ? 0.35f + 0.35f * Mathf.Sin(time * 40f) : 0f); // flickers when it is about to strike, like the sandbag
            var red = new Color(1f, 0.30f, 0.38f); glow.Billboard(at + Vector3.up * 0.35f, 0.75f * grow * 0.6f + 0.3f * wind, red, 0.35f + 0.4f * wind, Glow.Soft);
            if (f.age < 0.9f) { float r = 0.8f + f.age; glow.Flat(new Vector3(f.at.x, 0.05f, f.at.z), Vector3.right * r, Vector3.forward * r, red, 1f - f.age / 0.9f, Glow.MagicCircle, -time * 2.5f); }
            if (f.hunter) { Vector3 back = -f.v.ToUnity() * 0.16f; for (int k = 0; k < 3; k++) { Vector3 off = foes[i].right * (0.14f * (k - 1)); glow.Streak(at + Vector3.up * 0.3f + off, at + Vector3.up * 0.3f + off * 0.4f + back, 0.05f, red, 0.7f); } }
        }

        void DrawWard(Sim sim, Transform view, float time)
        {
            var at = new Vector3(sim.mageX, sim.mageY - 0.7f, sim.mageZ); glow.Billboard(at, 1.35f, WardColour, 0.8f, Glow.MagicCircle, time); glow.Billboard(at, 1.7f, WardColour, 0.4f, Glow.Soft);
        }

        public static readonly Color WardColour = new Color(0.55f, 0.80f, 1f);

        void DrawSpirit(Sim sim, int i, float time)
        {
            Spirit s = sim.spirits[i]; if (spirits[i].gameObject.activeSelf != s.on) { spirits[i].gameObject.SetActive(s.on); }
            if (!s.on) { return; }
            float grow = 1.45f * Mathf.SmoothStep(0f, 1f, s.age / 0.3f) * Mathf.Clamp01((sim.spirit_life - s.age) / 0.3f), tall = s.at.y > 0f ? 1f + Mathf.Clamp(s.v.y * 0.05f, -0.12f, 0.2f) : 0.86f + 0.05f * Mathf.Sin(time * 5f + i);
            spirits[i].localScale = new Vector3(grow / Mathf.Sqrt(tall), grow * tall, grow / Mathf.Sqrt(tall));
            spirits[i].SetPositionAndRotation(new Vector3(s.at.x, s.at.y + 0.04f, s.at.z), Quaternion.Euler(s.at.y > 0f ? Mathf.Clamp(s.v.y * -4f, -14f, 18f) : 0f, s.turn, 0f));
            Color colour = art.spells[Sim.SPIRIT];
            glow.Billboard(new Vector3(s.at.x, s.at.y + 0.28f, s.at.z), 0.5f * grow, colour, 0.35f, Glow.Soft);
            if (s.age < 0.8f) { float r = 0.9f + s.age * 0.6f; glow.Flat(new Vector3(s.at.x, 0.05f, s.at.z), Vector3.right * r, Vector3.forward * r, colour, 1f - s.age / 0.8f, Glow.MagicCircle, time * 2.5f); }
        }

        void DrawStar(Sim sim, int i, float time)
        {
            Star s = sim.stars[i]; if (!s.on) { return; }
            Color colour = art.spells[Sim.STAR]; Vector3 at = sim.StarAt(i).ToUnity(), last = at; Star back = s;
            for (int k = 1; k <= 7; k++) // the tail follows the same path, a moment earlier
            {
                back.t = Mathf.Max(0f, s.t - 0.018f * k); sim.stars[i] = back; Vector3 p = sim.StarAt(i).ToUnity();
                glow.Streak(last, p + (p - last) * 0.25f, 0.13f * (1f - k / 8f), colour, 0.9f - k * 0.1f); last = p;
            }
            sim.stars[i] = s;
            glow.Billboard(at, 0.75f, colour, 0.55f, Glow.Soft); glow.Billboard(at, 0.34f, colour, 1f, Glow.Flash, time * 8f);
        }
    }
}
