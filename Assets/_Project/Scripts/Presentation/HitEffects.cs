using System.Collections.Generic;
using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Sparks, flashes, dust and drifting motes, all drawn as one mesh.</summary>
    public class HitEffects : MonoBehaviour
    {
        enum Kind { Streak = 1, Dust = 2, Flash = 3, Ring = 6 }
        struct Bit { public Vector3 at, speed, line; public float life, age, size, stretch, drag, fall; public bool upright; public float drop, floor; public bool stain; public Color colour; public Kind kind; } // line = a bright cut mark along this direction. upright = a ring that faces the camera. drop = the size of the spot it leaves where it lands. stain = lies on the ground and fades

        const int Most = 420, Motes = 36;
        readonly Bit[] bits = new Bit[Most];
        readonly Vector3[] vertices = new Vector3[Most * 4], motes = new Vector3[Motes];
        readonly Color[] colours = new Color[Most * 4];
        readonly Vector2[] kinds = new Vector2[Most * 4];
        readonly List<Mesh> meshes = new List<Mesh>(); ArtSet art, own; int next; float owed, trailOwed; bool warned;

        public void Build(ArtSet set)
        {
            art = own = set;
            Another();
            for (int i = 0; i < Motes; i++) { motes[i] = new Vector3(Random.Range(-13f, 13f), Random.Range(0.1f, 4f), Random.Range(-13f, 13f)); }
        }

        // Everyone gets a sheet of their own, because sparks face whoever looks at them
        void Another()
        {
            var uv = new Vector2[Most * 4]; var triangles = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0);
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "Effects" }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(0, uv); mesh.SetUVs(1, kinds); mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            Transform view = Convert.Piece("Effects", mesh, art.effects, transform);
            view.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.gameObject.layer = Audience.Only(meshes.Count); meshes.Add(mesh);
        }

        /// <param name="look">the colours of the team these events happened to</param>
        /// <param name="attackers">the colour of the spirits that attack this team</param>
        public void React(Sim sim, int events, ArtSet look, Color attackers)
        {
            art = look; Vector3 feet = new Vector3(sim.x, sim.y + 0.05f, sim.z), contact = sim.hitSpot.ToUnity(), push = sim.hitWay.ToUnity().normalized, stop = sim.guardSpot.ToUnity(), outward = new Vector3(stop.x - sim.x, 0f, stop.z - sim.z).normalized;
            bool fight = sim.Fighting(); Vector3 slash = fight ? CutLine(sim) : Vector3.zero;
            if ((events & Sim.EV_HIT) != 0) { Burst(contact, push, fight ? 22 : 14, fight ? 9f : 6f, art.spark, fight ? 1.0f : 0.75f); Puff(contact, push * 1.5f, 5, 0.28f); if (fight) { Mark(contact, slash, 1.25f, 0.050f, 0.15f, Color.white); Burst(contact, push + slash, 10, 11f, art.slash, 0f); } }
            if ((events & Sim.EV_BIGHIT) != 0) { if (fight) { Mark(contact, slash, 2.3f, 0.10f, 0.22f, Color.white); Mark(contact, slash, 2.8f, 0.20f, 0.18f, art.slash); Burst(contact, push + slash, 26, 15f, art.slash, 0f); Halo(contact, 1.9f, 0.24f, art.spark); }
                Burst(contact, push + Vector3.up * 0.3f, 26, 9f, art.spark, 1.25f); Puff(contact, push * 2f, 9, 0.42f); if (contact.y < 2.6f) { Puff(new Vector3(contact.x, 0.1f, contact.z), Vector3.zero, 10, 0.5f); } }
            if ((events & Sim.EV_PARRY) != 0) { var gold = new Color(1f, 0.88f, 0.42f); Halo(stop, 2.6f, 0.34f, gold); Halo(stop, 1.5f, 0.26f, Color.white); Burst(stop, outward + Vector3.up * 0.4f, 46, 14f, gold, 2.1f); Shower(stop, outward, 24, gold); Ring(feet, 3.4f, 0.34f, gold); }
            if ((events & Sim.EV_BLOCK) != 0) { var steel = new Color(0.72f, 0.88f, 1f); Halo(stop, sim.stopHeavy ? 1.5f : 1.05f, 0.20f, steel); Burst(stop, outward, 8, 6f, steel, sim.stopHeavy ? 1.3f : 0.9f); Shower(stop, outward, sim.stopHeavy ? 34 : 20, new Color(1f, 0.72f, 0.30f)); Puff(feet, -outward * 1.8f, 6, 0.30f); }
            if ((events & Sim.EV_BREAK) != 0) { Burst(stop, outward + Vector3.up * 0.6f, 34, 9f, art.slash, 1.6f); }
            if ((events & Sim.EV_KO) != 0 && !(sim.fallen && sim.slain != Sim.WHOLE)) { Vector3 at = sim.fallen ? feet : new Vector3(sim.mageX, 0.05f, sim.mageZ); Ring(at, 7f, 0.7f, art.stripe); Burst(at + Vector3.up, Vector3.up, 46, 12f, art.slash, 3f); Puff(at, Vector3.zero, 24, 0.7f, 3f); }
            if ((events & Sim.EV_STEP) != 0) { Puff(feet, new Vector3(-sim.vx, 0f, -sim.vz) * 0.08f, 2, 0.13f); }
            if ((events & Sim.EV_DASH) != 0) { Puff(feet, new Vector3(-sim.dashX, 0.15f, -sim.dashZ) * 2.4f, 9, 0.36f); }
            if ((events & Sim.EV_JUMP) != 0) { Puff(feet, Vector3.zero, 6, 0.28f); }
            if ((events & Sim.EV_LAUNCH) != 0) { Ring(feet, 5.5f, 0.45f, art.stripe); Puff(feet, Vector3.zero, 26, 0.75f, 3.2f); Burst(feet, Vector3.up, 26, 15f, art.slash, 2.2f); }
            if ((events & Sim.EV_SLAM) != 0) { float s = sim.slam; Ring(feet, 3f + 6f * s, 0.35f + 0.25f * s, art.stripe); Puff(feet, Vector3.zero, 14 + (int)(26f * s), 0.45f + 0.5f * s, 2.5f + 3f * s); Burst(feet, Vector3.up * 0.8f, 10 + (int)(20f * s), 9f, art.spark, 1f + s); }
            if ((events & Sim.EV_BLAST) != 0) { Vector3 at = sim.blast.ToUnity(); Ring(at, 4.2f, 0.40f, art.spells[Sim.STAR]); Burst(at + Vector3.up * 0.4f, Vector3.up, 34, 11f, art.spells[Sim.STAR], 2.4f); Puff(at, Vector3.zero, 16, 0.6f, 2.6f); }
            if ((events & Sim.EV_RISE) != 0) { Vector3 at = sim.rise.ToUnity(); Ring(at, 3f, 0.4f, art.dust); Puff(at, Vector3.up * 2.5f, 24, 0.7f, 2.2f); Burst(at, Vector3.up * 1.5f, 14, 9f, art.dust, 0f); }
            if ((events & Sim.EV_SPIRIT) != 0) { Vector3 at = sim.bonk.ToUnity(); Burst(at + Vector3.up * 0.3f, Vector3.up, 16, 5f, art.spells[Sim.SPIRIT], 0.9f); }
            Vector3 foe = sim.foeSpot.ToUnity(); var red = attackers;
            if ((events & Sim.EV_FOE) != 0) { Burst(foe + Vector3.up * 0.2f, Vector3.up, 14, 4f, red, 0.7f); }
            if ((events & Sim.EV_FOEHIT) != 0) { Burst(foe, Vector3.up * 0.3f, 12, 7f, art.spark, 0.8f); }
            if ((events & Sim.EV_FOEDOWN) != 0) { Burst(foe, Vector3.up * 0.5f, 30, 8f, red, 1.5f); Puff(foe, Vector3.up * 0.6f, 8, 0.4f); Ring(new Vector3(foe.x, 0f, foe.z), 1.8f, 0.3f, red); }
            if ((events & Sim.EV_CUTSTONE) != 0 && sim.sliceCount > 0)
            {
                Slice s = sim.slices[sim.sliceCount - 1]; Vector3 at = s.at.ToUnity(), way = s.push.ToUnity(); at += new Vector3(sim.x - at.x, 0f, sim.z - at.z).normalized * (sim.StoneR(s.stone) + 0.05f);
                Burst(at, way.normalized, 22, 8f, art.spark, 1.1f); Puff(at, way * 0.5f, 12, 0.42f, 1.3f); if (s.whole) { Puff(new Vector3(at.x, 0.1f, at.z), Vector3.zero, 16, 0.55f, 2f); }
            }
            Vector3 mage = new Vector3(sim.mageX, sim.mageY - 0.3f, sim.mageZ), ram = sim.wardSpot.ToUnity();
            if ((events & Sim.EV_WARDHIT) != 0) { Burst(ram, (ram - mage).normalized, 20, 7f, SpellView.WardColour, 0.9f); }
            if ((events & Sim.EV_REFLECT) != 0) { Burst(ram, (ram - mage).normalized, 40, 12f, art.parry, 1.8f); }
            if ((events & Sim.EV_MAGEHIT) != 0) { Burst(ram, (mage - ram).normalized, 16, 6f, red, 0.6f); }
            if ((events & Sim.EV_BONK) != 0) { Burst(sim.bonk.ToUnity(), Vector3.up * 0.5f, 9, 5f, art.spells[Sim.SPIRIT], 0.6f); }
            if ((events & Sim.EV_LAND) != 0) { Puff(feet, Vector3.zero, 10, 0.34f); }
            art = own;
        }

        static readonly Color Sandy = new Color(0.95f, 0.76f, 0.50f);

        /// <summary>Everything a bow did this frame.</summary>
        public void Archery(Sim sim, ArtSet look)
        {
            art = look; var light = new Color(0.80f, 0.93f, 1f);
            for (int i = 0; i < sim.noteCount; i++)
            {
                BowNote n = sim.notes[i]; Vector3 at = n.at.ToUnity(), way = n.way.ToUnity(); float k = n.power;
                if (n.kind == Sim.NOTE_LOOSE && !n.perfect) { Burst(at, way, 5 + (int)(8f * k), 7f + 7f * k, art.slash, 0.15f + 0.25f * k); } // a perfect shot is a beam: see BowView
                if (n.kind == Sim.NOTE_HIT) { Burst(at, way, 10 + (int)(16f * k), 6f + 6f * k, n.perfect ? Color.white : art.spark, n.perfect ? 0f : 0.5f + 0.6f * k); if (n.perfect) { Halo(at, 1.5f, 0.30f, light); Shower(at, way, 26, Color.white); Mark(at, way, 2.6f, 0.13f, 0.20f, Color.white); } }
                if (n.kind == Sim.NOTE_THROW) { Halo(at, 0.9f, 0.20f, light); Puff(new Vector3(sim.x, sim.y + 0.05f, sim.z), -way * 0.8f, 8, 0.30f); }
                if (n.kind == Sim.NOTE_PIERCE) { Burst(at, way, 26, 12f, Color.white, 0f); Halo(at, 1.3f, 0.28f, light); Shower(at, way, 22, Color.white); Mark(at, way, 2.4f, 0.12f, 0.18f, Color.white); }
                if (n.kind == Sim.NOTE_LANCE) { Burst(at, -way + Vector3.up * 0.4f, 26, 10f, art.spells[0], 1.0f); Halo(at, 1.2f, 0.22f, art.spells[0]); }
                if (n.kind == Sim.NOTE_QUAKE && k > 0.5f) { Ring(at, sim.quake_radius * 1.3f, 0.5f, art.dust); Puff(at, Vector3.up * 1.5f, 34, 0.9f, 4.5f); Burst(at + Vector3.up * 0.2f, Vector3.up * 1.6f, 34, 11f, art.dust, 0f); }
                if (n.kind == Sim.NOTE_MANA) { Burst(at, Vector3.up * 0.5f, 18, 5f, new Color(1f, 0.86f, 0.45f), 0.6f); }
                if (n.kind == Sim.NOTE_BLINK) { Halo(at, 2.4f, 0.35f, light); Burst(at, Vector3.up, 30, 9f, light, 0.8f); Vector3 gone = sim.blinkFrom.ToUnity(); Halo(gone, 2.4f, 0.35f, light); Burst(gone, Vector3.up, 30, 9f, light, 0.8f); }
                if (n.kind == Sim.NOTE_SNARED) { var hot = new Color(0.80f, 0.30f, 1f); Halo(at, 3.2f, 0.45f, hot); Burst(at, Vector3.up * 0.3f, 50, 12f, hot, 1.2f); }
                if (n.kind == Sim.NOTE_ORDER) { Halo(at + Vector3.up * 0.1f, 1.6f, 0.30f, art.spells[2]); }
                if (n.kind == Sim.NOTE_STICK) { Burst(at, -way + Vector3.up * 0.4f, 7 + (int)(8f * k), 5f, art.spark, 0.25f); Puff(at, -way * 0.8f, 3 + (int)(4f * k), 0.20f); }
                if (n.kind == Sim.NOTE_ONTIME) { Add(new Bit { at = at, life = 0.13f, size = 0.45f + 0.12f * k, colour = new Color(1f, 0.90f, 0.50f), kind = Kind.Flash }); if (n.perfect) { Halo(at, 0.9f, 0.20f, new Color(1f, 0.90f, 0.50f)); } }
                if (n.kind == Sim.NOTE_DEADLY) { var hot = new Color(1f, 0.25f, 0.20f); Add(new Bit { at = at, life = 0.05f, size = 0.8f, colour = hot, kind = Kind.Flash }); Halo(at, 0.7f, 0.05f, Color.white); }
                if (n.kind == Sim.NOTE_SLIP) { Halo(at, 1.5f, 0.24f, light); Burst(at, -way + Vector3.up * 0.2f, 16, 7f, art.stripe, 0f); Puff(new Vector3(at.x, sim.y + 0.05f, at.z), Vector3.zero, 9, 0.32f, 1.6f); }
                if (n.kind == Sim.NOTE_GLINT) { Add(new Bit { at = at, life = 0.30f, size = 0.75f, colour = Color.white, kind = Kind.Flash }); Halo(at, 0.8f, 0.30f, light); }
                if (n.kind == Sim.NOTE_FLUNG) { Puff(new Vector3(at.x, sim.y + 0.1f, at.z), way * 2f, 14, 0.45f, 1.6f); }
                if (n.kind == Sim.NOTE_TECH) { Ring(at - Vector3.up * 0.2f, 2.0f, 0.28f, art.stripe); Puff(at, way * 1.5f, 12, 0.35f, 1.5f); }
                if (n.kind == Sim.NOTE_AWAY) { Halo(at, 1.5f, 0.24f, art.spark); }
                if (n.kind == Sim.NOTE_WINDED) { Puff(at, Vector3.up * 0.3f, 6, 0.20f, 0.4f); }
                if (n.kind == Sim.NOTE_SLICE) { Mark(at, way, 1.5f, 0.022f, 0.16f, Color.white); Mark(at, way, 1.9f, 0.05f, 0.10f, new Color(1f, 0.86f, 0.80f)); }
                if (n.kind == Sim.NOTE_STAB) { Puff(at - Vector3.up * 0.1f, Vector3.zero, 9, 0.24f, 1.3f); if (!n.perfect) { Halo(at, 0.8f, 0.16f, art.spark); } }
                if (n.kind == Sim.NOTE_COLLAPSE) { Puff(at, Vector3.zero, 12, 0.34f, 1.5f); }
                if (n.kind == Sim.NOTE_BLEED && sim.blood > 0f) { if (n.perfect) { Pool(at, k * Mathf.Sqrt(sim.blood)); } else { Bleed(at, way, k * sim.blood, sim.under); } }
                if (n.kind == Sim.NOTE_BLOCKED) { var steel = new Color(0.72f, 0.88f, 1f); Halo(at, 0.9f, 0.18f, steel); Shower(at, -way, 14, new Color(1f, 0.72f, 0.30f)); }
                if (n.kind == Sim.NOTE_LAUNCH) { float s = Mathf.Clamp01((k - 5f) / 11f); Puff(at - Vector3.up * 0.9f, way * -1.2f, 4 + (int)(12f * s), 0.26f + 0.24f * s); if (s > 0.3f) { Halo(at, 1.2f + 2.2f * s, 0.20f + 0.10f * s, Color.white); Burst(at, way, 10 + (int)(26f * s), 8f + 12f * s, art.slash, 0.8f + 1.4f * s); } }
                if (n.kind == Sim.NOTE_BOUNCE) { if (n.perfect) { Halo(at, 1.8f, 0.24f, art.dust); Burst(at, way, 18, 8f, art.dust, 0f); } else { Ring(at + Vector3.up * 0.04f, 2.6f, 0.28f, art.dust); } Puff(at, way * 1.5f, 16, 0.40f, 2.2f); }
                if (n.kind == Sim.NOTE_CANCEL) { Halo(at, 1.1f, 0.16f, light); }
                if (n.kind == Sim.NOTE_FLAP) { var down = new Color(0.86f, 0.90f, 1f); Burst(at - Vector3.up * 0.5f, Vector3.down * 0.8f, 7, 3.5f, down, 0.25f); if (at.y < 4f) { Puff(new Vector3(at.x, 0.1f, at.z), Vector3.zero, 9, 0.35f, 2.2f); } }
                if (n.kind == Sim.NOTE_TOUCH) { Puff(at + Vector3.up * 0.05f, Vector3.zero, 5 + (int)(8f * k), 0.24f + 0.14f * k, 1.4f); }
                if (n.kind == Sim.NOTE_SAND) { Ring(at + Vector3.up * 0.05f, sim.sand_radius * 1.15f, 0.55f, Sandy); Burst(at + Vector3.up * 0.1f, Vector3.up * 1.4f, 34, 7f, Sandy, 0f); Puff(at, Vector3.up * 0.8f, 22, 0.6f, 3.4f); }
                if (n.kind == Sim.NOTE_GRAB) { Burst(at, Vector3.up * (k > 0.5f ? 2f : 0.8f), k > 0.5f ? 34 : 16, k > 0.5f ? 8f : 4f, Sandy, 0f); Puff(new Vector3(at.x, 0.08f, at.z), Vector3.up * 0.4f, k > 0.5f ? 12 : 6, 0.30f, 1.0f); }
                if (n.kind == Sim.NOTE_GUST) { var breeze = new Color(0.80f, 0.98f, 1f); if (k < 0.25f) { Ring(new Vector3(at.x, 0.06f, at.z), sim.gale_radius * 1.4f, 0.45f, breeze); Burst(at, Vector3.up * 0.8f, 20, 7f, breeze, 0.8f); } else if (k < 0.75f) { Burst(at, way * -1f, 9, 6f, breeze, 0.5f); } else { Halo(at, 3.4f, 0.40f, breeze); Burst(at, Vector3.up * 0.6f, 44, 10f, breeze, 1.2f); } }
            }
            // Thrown hard, he drags a trail behind him
            float pace = Mathf.Sqrt(sim.vx * sim.vx + sim.vy * sim.vy + sim.vz * sim.vz); if (sim.Trapped() && pace > 8f && Random.value < Time.deltaTime * 40f) { Puff(new Vector3(sim.x, sim.y + 0.8f, sim.z), Vector3.zero, 1, 0.20f + 0.02f * pace); }
            art = own;
        }

        /// <summary>A column hits the ground: dust all along it.</summary>
        public void Crash(Vector3 from, Vector3 to)
        {
            Vector3 side = Vector3.Cross(Vector3.up, to - from).normalized; int count = 3 + (int)((to - from).magnitude * 1.2f);
            for (int i = 0; i < count; i++) { Vector3 at = Vector3.Lerp(from, to, (i + 0.5f) / count) + Vector3.up * 0.15f; Puff(at, side * 2.2f, 5, 0.6f); Puff(at, side * -2.2f, 5, 0.6f); Burst(at, Vector3.up, 5, 9f, art.dust, 0f); }
            Ring((from + to) * 0.5f, 5f, 0.5f, art.dust);
        }

        void Burst(Vector3 at, Vector3 way, int count, float speed, Color colour, float flash)
        {
            if (flash > 0f) { Add(new Bit { at = at, life = 0.11f, size = flash, colour = colour, kind = Kind.Flash }); }
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (way + Random.onUnitSphere * 0.95f).normalized * (speed * Random.Range(0.35f, 1f));
                Add(new Bit { at = at, speed = v, life = Random.Range(0.14f, 0.34f), size = Random.Range(0.018f, 0.045f), stretch = 0.055f, drag = 5f, fall = 9f, colour = colour, kind = Kind.Streak });
            }
        }

        // The direction the blade travels through what it hits, seen from behind the attacker
        static Vector3 CutLine(Sim sim)
        {
            if (sim.weapon == Sim.SPEAR) { return Quaternion.Euler(0f, sim.yaw, 0f) * (sim.cut == Sim.OVERHEAD ? Vector3.right : Vector3.forward); }
            Vector3 right = Quaternion.Euler(0f, sim.yaw, 0f) * Vector3.right; float tilt = sim.cut == Sim.STRIKE1 ? 33f : sim.cut == Sim.STRIKE2 ? -17f : sim.cut == Sim.STRIKE3 ? 66f : sim.cut == Sim.OVERHEAD ? (sim.lane == Sim.FROM_LEFT ? -6f : sim.lane == Sim.FROM_RIGHT ? 6f : 88f) : 4f;
            return (right * Mathf.Cos(tilt * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(tilt * Mathf.Deg2Rad)).normalized;
        }

        void Mark(Vector3 at, Vector3 line, float length, float width, float life, Color colour) { Add(new Bit { at = at, line = line * length, life = life, size = width, colour = colour, kind = Kind.Streak }); }
        void Halo(Vector3 at, float reach, float life, Color colour) { Add(new Bit { at = at, life = life, size = reach, colour = colour, kind = Kind.Ring, upright = true }); }

        // Sparks off steel: they fly far, fall and bounce
        void Shower(Vector3 at, Vector3 way, int count, Color colour)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (way * 0.4f + Vector3.up * 0.7f + Random.onUnitSphere).normalized * Random.Range(2.5f, 8f);
                Add(new Bit { at = at, speed = v, life = Random.Range(0.30f, 0.65f), size = Random.Range(0.012f, 0.026f), stretch = 0.035f, drag = 1.2f, fall = 15f, colour = colour, kind = Kind.Streak });
            }
        }

        void Ring(Vector3 at, float reach, float life, Color colour) { Add(new Bit { at = at + Vector3.up * 0.06f, life = life, size = reach, colour = colour, kind = Kind.Ring }); }

        // A glint on the enemy's blade as he draws back: the moment to raise your guard
        void Warn(Sim enemy)
        {
            bool winding = enemy.state == Sim.CUT && enemy.cut != Sim.STRIKE2 && enemy.t < enemy.Windup(enemy.cut); if (winding && !warned) { Vector3 tip = enemy.bones[Sim.B_BLADE].b.ToUnity(); Add(new Bit { at = tip, life = 0.24f, size = 0.85f, colour = new Color(1f, 0.35f, 0.3f), kind = Kind.Flash }); Add(new Bit { at = tip, life = 0.20f, size = 0.40f, colour = own.stripe, kind = Kind.Flash }); }
            warned = winding;
        }

        // While a jump charges, light is pulled in toward his feet. While he flies, it streams off behind him.
        void Flow(Sim sim, float dt)
        {
            Vector3 feet = new Vector3(sim.x, sim.y, sim.z); float rate = sim.charging ? 30f + 110f * sim.charge : sim.super && Mathf.Abs(sim.vy) > 7f ? 90f : 0f;
            if (rate <= 0f) { return; } owed += rate * dt;
            while (owed >= 1f)
            {
                owed -= 1f;
                if (sim.charging)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), far = Random.Range(1.3f, 2.4f); Vector3 from = feet + new Vector3(Mathf.Cos(a) * far, Random.Range(0.05f, 1.5f), Mathf.Sin(a) * far);
                    Add(new Bit { at = from, speed = (feet + Vector3.up * 0.4f - from) * 4.2f, life = 0.22f, size = 0.022f + 0.02f * sim.charge, stretch = 0.045f, colour = art.slash, kind = Kind.Streak });
                }
                else { Vector3 side = Random.onUnitSphere * 0.5f; Add(new Bit { at = feet + Vector3.up * Random.Range(0f, 1.6f) + side, speed = new Vector3(0f, -sim.vy * 0.25f, 0f), life = 0.28f, size = 0.022f, stretch = 0.10f, colour = art.stripe, kind = Kind.Streak }); }
            }
        }

        // A little blood: one thin fan of drops along the cut. Each leaves a small spot where it lands, and the spots fade.
        static readonly Color Blood = new Color(0.50f, 0.03f, 0.07f);
        void Bleed(Vector3 at, Vector3 way, float much, float ground)
        {
            Mark(at, way, 0.34f, 0.016f, 0.22f, Blood); int count = Mathf.RoundToInt(15f * much);
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (way + Random.onUnitSphere * 0.32f).normalized * Random.Range(1.2f, 4.2f);
                Add(new Bit { at = at, speed = v, life = 1.4f, size = Random.Range(0.011f, 0.024f), stretch = 0.030f, drag = 1.0f, fall = 11f, colour = Blood, kind = Kind.Streak, drop = Random.Range(0.030f, 0.085f), floor = ground });
            }
        }

        // What gathers under him: small, and it stops
        void Pool(Vector3 at, float size) { Add(new Bit { at = at + Vector3.up * 0.022f, life = 9f, size = 0.42f * size, colour = Blood, kind = Kind.Dust, stain = true }); }

        // Dust and streaks behind someone who was sent flying
        void Fling(Sim sim, float dt)
        {
            if (!sim.flung) { return; } trailOwed += 70f * dt; Vector3 fast = new Vector3(sim.vx, sim.vy, sim.vz);
            while (trailOwed >= 1f) { trailOwed -= 1f; Add(new Bit { at = new Vector3(sim.x, sim.y + 0.9f, sim.z) + Random.onUnitSphere * 0.4f, speed = fast * 0.15f, life = 0.26f, size = 0.020f, stretch = 0.16f, colour = own.dust, kind = Kind.Streak }); }
        }

        void Puff(Vector3 at, Vector3 drift, int count, float size, float spread = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * (Random.Range(0.5f, 1.7f) * spread);
                Add(new Bit { at = at, speed = drift * Random.Range(0.5f, 1f) + new Vector3(ring.x, Random.Range(0.1f, 0.7f), ring.y), life = Random.Range(0.28f, 0.55f), size = size * Random.Range(0.5f, 1f), drag = 4.5f, fall = -0.4f, colour = art.dust, kind = Kind.Dust });
            }
        }

        void Add(Bit bit) { bits[next] = bit; next = (next + 1) % (Most - Motes); }

        public void Draw(Sim sim, Audience audience, float dt)
        {
            while (meshes.Count < audience.Count) { Another(); } if (sim.freeze > 0f) { dt *= 0.15f; } // everything holds its breath on a hit
            Flow(sim, dt); if (sim.rival != null) { Flow(sim.rival, dt); Warn(sim.rival); Fling(sim, dt); Fling(sim.rival, dt); }
            for (int i = 0; i < Most - Motes; i++) { Move(ref bits[i], dt); }
            for (int i = 0; i < Motes; i++) { float t = Time.time * 0.5f + i; motes[i] += new Vector3(0.7f + 0.4f * Mathf.Sin(t), 0.12f * Mathf.Sin(t * 2.1f), 0.25f * Mathf.Cos(t * 1.3f)) * dt; if (motes[i].x > 13f) { motes[i] = new Vector3(-13f, Random.Range(0.1f, 4f), Random.Range(-13f, 13f)); } }
            foreach (Viewer v in audience)
            {
                Vector3 right = v.eye.right, up = v.eye.up, look = v.eye.forward; for (int i = 0; i < Most; i++) { if (i >= Most - Motes) { DrawMote(i, i - (Most - Motes), right, up); } else { DrawBit(i, right, up, look); } }
                Mesh mesh = meshes[v.index]; mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(1, kinds);
            }
        }

        static void Move(ref Bit b, float dt)
        {
            b.age += dt; if (b.life <= 0f || b.age >= b.life || b.stain) { return; }
            b.speed *= Mathf.Exp(-b.drag * dt); b.speed += Vector3.down * (b.fall * dt); b.at += b.speed * dt;
            if (b.drop > 0f) { if (b.at.y < b.floor + 0.02f) { b = new Bit { at = new Vector3(b.at.x, b.floor + 0.02f, b.at.z), life = 6f, size = b.drop, colour = b.colour, kind = Kind.Dust, stain = true }; } }
            else if (b.at.y < 0.03f) { b.at.y = 0.03f; b.speed.y = Mathf.Abs(b.speed.y) * 0.3f; }
        }

        void DrawBit(int i, Vector3 right, Vector3 up, Vector3 look)
        {
            ref Bit b = ref bits[i]; if (b.life <= 0f || b.age >= b.life) { Hide(i); return; }
            if (b.stain)
            {
                float grow = b.size * Mathf.Min(1f, 0.25f + 0.75f * Mathf.Sqrt(b.age / Mathf.Max(0.05f, b.size * 4f))), left = b.age / b.life; Color dry = b.colour; dry.a = Mathf.Clamp01((1f - left) * 3f); Quad(i, b.at, Vector3.right * grow, Vector3.forward * grow * 0.86f, dry, Kind.Dust, i * 0.37f); return;
            }
            float k = b.age / b.life; Color c = b.colour; Vector3 a = right, u = up; float w = b.size, h = b.size;
            if (b.line.sqrMagnitude > 0f) { a = b.line.normalized; u = Vector3.Cross(look, a).normalized; w = b.line.magnitude * (0.55f + 0.45f * Mathf.Sqrt(k)); h = b.size * (1f - k); }
            else if (b.kind == Kind.Streak)
            {
                Vector3 way = Vector3.ProjectOnPlane(b.speed, look);
                a = way.sqrMagnitude > 1e-4f ? way.normalized : right; u = Vector3.Cross(look, a);
                w = b.size + b.speed.magnitude * b.stretch * (1f - k); h = b.size * (1f - k * 0.7f);
            }
            else if (b.kind == Kind.Dust) { w = h = b.size * (0.55f + 0.75f * Mathf.Sqrt(k)); c.a = 1f - k; }
            else if (b.kind == Kind.Ring) { if (!b.upright) { a = Vector3.right; u = Vector3.forward; } w = h = b.size * (0.15f + 0.85f * Mathf.Sqrt(k)); c.a = (1f - k) * (1f - k); }
            else { w = h = b.size * (0.7f + 0.5f * k); c.a = 1f - k; }
            Quad(i, b.at, a * w, u * h, c, b.kind, i * 0.37f);
        }

        void DrawMote(int slot, int i, Vector3 right, Vector3 up)
        {
            float t = Time.time * 0.5f + i, turn = t * 3f; Vector3 a = right * Mathf.Cos(turn) + up * Mathf.Sin(turn), u = up * Mathf.Cos(turn) - right * Mathf.Sin(turn);
            Color c = art.stripe; c.a = 0.8f;
            Quad(slot, motes[i], a * 0.028f, u * (0.012f * (0.4f + Mathf.Abs(Mathf.Sin(t * 4f)))), c, Kind.Streak, 0f);
        }

        void Quad(int i, Vector3 at, Vector3 a, Vector3 u, Color c, Kind kind, float seed)
        {
            int v = i * 4;
            vertices[v] = at - a - u; vertices[v + 1] = at - a + u; vertices[v + 2] = at + a + u; vertices[v + 3] = at + a - u;
            for (int k = 0; k < 4; k++) { colours[v + k] = c; kinds[v + k] = new Vector2((float)kind, seed); }
        }

        void Hide(int i) { int v = i * 4; vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero; }
    }
}
