using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Sparks, flashes, dust and drifting motes, all drawn as one mesh.</summary>
    public class HitEffects : MonoBehaviour
    {
        enum Kind { Streak = 1, Dust = 2, Flash = 3 }
        struct Bit { public Vector3 at, speed; public float life, age, size, stretch, drag, fall; public Color colour; public Kind kind; }

        const int Most = 220, Motes = 36;
        readonly Bit[] bits = new Bit[Most];
        readonly Vector3[] vertices = new Vector3[Most * 4], motes = new Vector3[Motes];
        readonly Color[] colours = new Color[Most * 4];
        readonly Vector2[] kinds = new Vector2[Most * 4];
        Mesh mesh; ArtSet art; int next;

        public void Build(ArtSet set)
        {
            art = set;
            var uv = new Vector2[Most * 4]; var triangles = new int[Most * 6];
            for (int i = 0; i < Most; i++)
            {
                uv[i * 4] = new Vector2(0, 0); uv[i * 4 + 1] = new Vector2(0, 1); uv[i * 4 + 2] = new Vector2(1, 1); uv[i * 4 + 3] = new Vector2(1, 0);
                int v = i * 4, t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = "Effects" }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(0, uv); mesh.SetUVs(1, kinds); mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100f);
            Transform view = Convert.Piece("Effects", mesh, art.effects, transform);
            view.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < Motes; i++) { motes[i] = new Vector3(Random.Range(-9f, 9f), Random.Range(0.1f, 4f), Random.Range(-9f, 9f)); }
        }

        public void React(Sim sim, int events)
        {
            Vector3 feet = new Vector3(sim.x, sim.y + 0.05f, sim.z), bag = new Vector3(sim.bagX, 1.2f, sim.bagZ);
            Vector3 toFighter = new Vector3(sim.x - sim.bagX, 0f, sim.z - sim.bagZ).normalized;
            Vector3 contact = bag + toFighter * 0.42f, push = new Vector3(sim.bagVX, 0f, sim.bagVZ).normalized;
            if ((events & Sim.EV_HIT) != 0) { Burst(contact, push, 14, 6f, art.spark, 0.75f); Puff(contact, push * 1.5f, 5, 0.28f); }
            if ((events & Sim.EV_BIGHIT) != 0) { Burst(contact, push + Vector3.up * 0.3f, 26, 9f, art.spark, 1.25f); Puff(contact, push * 2f, 9, 0.42f); Puff(new Vector3(bag.x, 0.1f, bag.z), Vector3.zero, 10, 0.5f); }
            if ((events & Sim.EV_PARRY) != 0) { Burst(contact + toFighter * 0.35f, toFighter + Vector3.up * 0.4f, 30, 10f, art.parry, 1.5f); }
            if ((events & Sim.EV_BLOCK) != 0) { Burst(contact + toFighter * 0.35f, toFighter, 10, 5f, art.spark, 0.6f); }
            if ((events & Sim.EV_STEP) != 0) { Puff(feet, new Vector3(-sim.vx, 0f, -sim.vz) * 0.08f, 2, 0.13f); }
            if ((events & Sim.EV_DASH) != 0) { Puff(feet, new Vector3(-sim.dashX, 0.15f, -sim.dashZ) * 2.4f, 9, 0.36f); }
            if ((events & Sim.EV_JUMP) != 0) { Puff(feet, Vector3.zero, 6, 0.28f); }
            if ((events & Sim.EV_LAND) != 0) { Puff(feet, Vector3.zero, 10, 0.34f); }
        }

        void Burst(Vector3 at, Vector3 way, int count, float speed, Color colour, float flash)
        {
            Add(new Bit { at = at, life = 0.11f, size = flash, colour = colour, kind = Kind.Flash });
            for (int i = 0; i < count; i++)
            {
                Vector3 v = (way + Random.onUnitSphere * 0.95f).normalized * (speed * Random.Range(0.35f, 1f));
                Add(new Bit { at = at, speed = v, life = Random.Range(0.14f, 0.34f), size = Random.Range(0.018f, 0.045f), stretch = 0.055f, drag = 5f, fall = 9f, colour = colour, kind = Kind.Streak });
            }
        }

        void Puff(Vector3 at, Vector3 drift, int count, float size)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(0.5f, 1.7f);
                Add(new Bit { at = at, speed = drift * Random.Range(0.5f, 1f) + new Vector3(ring.x, Random.Range(0.1f, 0.7f), ring.y), life = Random.Range(0.28f, 0.55f), size = size * Random.Range(0.5f, 1f), drag = 4.5f, fall = -0.4f, colour = art.dust, kind = Kind.Dust });
            }
        }

        void Add(Bit bit) { bits[next] = bit; next = (next + 1) % (Most - Motes); }

        public void Draw(Sim sim, Transform eye, float dt)
        {
            if (sim.freeze > 0f) { dt *= 0.15f; } // everything holds its breath on a hit
            Vector3 right = eye.right, up = eye.up, look = eye.forward;
            for (int i = 0; i < Most; i++)
            {
                if (i >= Most - Motes) { DrawMote(i, i - (Most - Motes), right, up, dt); continue; }
                ref Bit b = ref bits[i];
                b.age += dt;
                if (b.life <= 0f || b.age >= b.life) { Hide(i); continue; }
                b.speed *= Mathf.Exp(-b.drag * dt); b.speed += Vector3.down * (b.fall * dt); b.at += b.speed * dt;
                if (b.at.y < 0.03f) { b.at.y = 0.03f; b.speed.y = Mathf.Abs(b.speed.y) * 0.3f; }
                float k = b.age / b.life; Color c = b.colour; Vector3 a = right, u = up; float w = b.size, h = b.size;
                if (b.kind == Kind.Streak)
                {
                    Vector3 way = Vector3.ProjectOnPlane(b.speed, look);
                    a = way.sqrMagnitude > 1e-4f ? way.normalized : right; u = Vector3.Cross(look, a);
                    w = b.size + b.speed.magnitude * b.stretch * (1f - k); h = b.size * (1f - k * 0.7f);
                }
                else if (b.kind == Kind.Dust) { w = h = b.size * (0.55f + 0.75f * Mathf.Sqrt(k)); c.a = 1f - k; }
                else { w = h = b.size * (0.7f + 0.5f * k); c.a = 1f - k; }
                Quad(i, b.at, a * w, u * h, c, b.kind, i * 0.37f);
            }
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(1, kinds);
        }

        void DrawMote(int slot, int i, Vector3 right, Vector3 up, float dt)
        {
            float t = Time.time * 0.5f + i;
            motes[i] += new Vector3(0.7f + 0.4f * Mathf.Sin(t), 0.12f * Mathf.Sin(t * 2.1f), 0.25f * Mathf.Cos(t * 1.3f)) * dt;
            if (motes[i].x > 9f) { motes[i] = new Vector3(-9f, Random.Range(0.1f, 4f), Random.Range(-9f, 9f)); }
            float turn = t * 3f; Vector3 a = right * Mathf.Cos(turn) + up * Mathf.Sin(turn), u = up * Mathf.Cos(turn) - right * Mathf.Sin(turn);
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
