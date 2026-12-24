using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mage's spells in the arena: the aiming circle, stars in flight, raised stones and spirits.</summary>
    public class SpellView : MonoBehaviour
    {
        Transform[] stones, spirits; GlowSheet glow; ArtSet art;

        public void Build(ArtSet set)
        {
            art = set; glow = new GlowSheet("Spell glow", art, transform, 60);
            stones = new Transform[4]; spirits = new Transform[3];
            for (int i = 0; i < stones.Length; i++) { stones[i] = Convert.Piece("Raised stone", art.pillars[3], art.stone, transform); }
            for (int i = 0; i < spirits.Length; i++) { spirits[i] = Convert.Piece("Spirit", art.spirit, art.character, transform); }
        }

        public void Draw(Sim sim, Transform view)
        {
            float time = Time.time; glow.Begin(view);
            if (sim.mageMode) { DrawAim(sim, time); }
            for (int i = 0; i < stones.Length; i++) { DrawStone(sim, i, time); }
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

        void DrawStone(Sim sim, int i, float time)
        {
            float up = sim.StoneUp(i); bool seen = up > 0.01f; if (stones[i].gameObject.activeSelf != seen) { stones[i].gameObject.SetActive(seen); }
            if (!seen) { return; }
            Stone s = sim.stones[i]; float jolt = s.age < 0.35f || s.age > sim.stone_life - 0.6f ? 0.02f * Mathf.Sin(time * 90f) : 0f;
            stones[i].localScale = new Vector3(0.74f, 0.86f, 0.74f);
            stones[i].SetPositionAndRotation(new Vector3(s.x + jolt, (up - 1f) * (Sim.STONE_H + 0.6f), s.z), Quaternion.Euler(0f, i * 97f, 0f));
            float fresh = Mathf.Clamp01(1f - s.age / 0.9f);
            glow.Flat(new Vector3(s.x, 0.05f, s.z), Vector3.right * (1.3f + s.age), Vector3.forward * (1.3f + s.age), art.spells[Sim.STONE], fresh, Glow.MagicCircle, time * 2f);
        }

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
