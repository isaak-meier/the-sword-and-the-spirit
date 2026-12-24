using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mage's stones, and what is left of them when the sword goes through.</summary>
    public class StoneView
    {
        class Rubble { public Transform piece; public Vector3 speed, spin; public float age = 99f, size; public Mesh mesh; }

        const float Lasts = 3.2f;
        static readonly Color CutLit = new Color32(0xFF, 0xDC, 0xB0, 255), CutShade = new Color32(0xB9, 0x7C, 0x88, 255);

        readonly Transform[] stones = new Transform[8]; readonly bool[] changed = new bool[8]; readonly Rubble[] rubble = new Rubble[20];
        readonly ArtSet art, enemy; readonly Mesh whole; int next;

        public StoneView(ArtSet art, ArtSet enemy, Transform parent)
        {
            this.art = art; this.enemy = enemy; whole = Object.Instantiate(art.pillars[3]); whole.name = "Raised stone";
            Vector3[] at = whole.vertices; for (int i = 0; i < at.Length; i++) { at[i] = new Vector3(at[i].x * 0.74f, at[i].y * 0.86f, at[i].z * 0.74f); } whole.vertices = at; whole.RecalculateBounds();
            whole = Whole(whole);
            for (int i = 0; i < stones.Length; i++) { stones[i] = Convert.Piece("Raised stone", whole, art.stone, parent); }
            for (int i = 0; i < rubble.Length; i++) { rubble[i] = new Rubble { piece = Convert.Piece("Rubble", null, art.prop, parent) }; rubble[i].piece.gameObject.SetActive(false); }
        }

        // Pillars have no underside because nobody sees it. A stone that gets cut open needs one, or you look straight inside.
        static Mesh Whole(Mesh open)
        {
            float floor = float.MaxValue; foreach (Vector3 p in open.vertices) { floor = Mathf.Min(floor, p.y); }
            MeshSlicer.Cut(open, new Vector3(0f, floor + 0.04f, 0f), Vector3.up, CutLit, CutShade, out Mesh closed, out Mesh scrap); Object.Destroy(open); Object.Destroy(scrap); return closed;
        }

        public void Draw(Sim sim, GlowSheet glow, float dt)
        {
            for (int i = 0; i < sim.sliceCount; i++) { Slice(sim, sim.slices[i]); }
            sim.sliceCount = 0;
            if (sim.rival != null) { for (int i = 0; i < sim.rival.sliceCount; i++) { Slice(sim, sim.rival.slices[i]); } sim.rival.sliceCount = 0; }
            for (int i = 0; i < stones.Length; i++) { DrawStone(sim, i, glow); }
            if (sim.freeze > 0f) { dt *= 0.1f; }
            foreach (Rubble r in rubble) { Fall(r, dt); }
        }

        void DrawStone(Sim sim, int i, GlowSheet glow)
        {
            float up = sim.StoneUp(i); bool seen = up > 0.01f; if (stones[i].gameObject.activeSelf != seen) { stones[i].gameObject.SetActive(seen); }
            if (!seen) { return; }
            Stone s = sim.stones[i]; if (s.cuts == 0 && changed[i]) { Object.Destroy(stones[i].GetComponent<MeshFilter>().sharedMesh); stones[i].GetComponent<MeshFilter>().sharedMesh = whole; changed[i] = false; }
            float time = Time.time, jolt = s.age < 0.35f || s.age > sim.stone_life - 0.6f ? 0.02f * Mathf.Sin(time * 90f) : 0f;
            stones[i].SetPositionAndRotation(new Vector3(s.x + jolt, (up - 1f) * (Sim.STONE_H + 0.6f), s.z), Quaternion.Euler(0f, i * 97f, 0f));
            float r = 1.3f + s.age; glow.Flat(new Vector3(s.x, 0.05f, s.z), Vector3.right * r, Vector3.forward * r, (i < 4 ? art : enemy).spells[Sim.STONE], Mathf.Clamp01(1f - s.age / 0.9f), Glow.MagicCircle, time * 2f);
        }

        void Slice(Sim sim, Slice s)
        {
            Transform stone = stones[s.stone]; MeshFilter shape = stone.GetComponent<MeshFilter>(); Mesh old = shape.sharedMesh;
            Vector3 push = s.push.ToUnity(), normal = s.normal.ToUnity(), point = stone.InverseTransformPoint(s.at.ToUnity()), across = Quaternion.Inverse(stone.rotation) * normal;
            MeshSlicer.Cut(old, point, across, CutLit, CutShade, out Mesh above, out Mesh below);
            if (above != null) { if (s.whole) { Crumble(above, stone, push + normal * 1.6f); } else { Throw(above, stone, push + normal * 1.5f + Vector3.up * 0.8f, 1f); } }
            if (s.whole) { if (below != null) { Crumble(below, stone, push * 0.5f - normal * 1.4f); } }
            else if (below != null) { shape.sharedMesh = below; if (changed[s.stone]) { Object.Destroy(old); } changed[s.stone] = true; return; }
            if (changed[s.stone]) { Object.Destroy(old); shape.sharedMesh = whole; changed[s.stone] = false; }
        }

        // A heavy cut also breaks each half once more
        void Crumble(Mesh mesh, Transform stone, Vector3 speed)
        {
            Vector3 middle = Middle(mesh), crack = (Random.onUnitSphere + Vector3.up * 0.8f).normalized; MeshSlicer.Cut(mesh, middle, crack, CutLit, CutShade, out Mesh a, out Mesh b); Object.Destroy(mesh);
            Vector3 way = stone.rotation * crack; if (a != null) { Throw(a, stone, speed + way * 1.3f, 1.6f); } if (b != null) { Throw(b, stone, speed - way * 0.8f, 1.6f); }
        }

        static Vector3 Middle(Mesh mesh) { Vector3[] at = mesh.vertices; Vector3 low = at[0], high = at[0]; foreach (Vector3 p in at) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); } return (low + high) * 0.5f; }

        void Throw(Mesh mesh, Transform stone, Vector3 speed, float tumble)
        {
            Rubble r = rubble[next]; next = (next + 1) % rubble.Length; if (r.mesh != null) { Object.Destroy(r.mesh); }
            Vector3 middle = Middle(mesh); Vector3[] at = mesh.vertices; float size = 0f; for (int i = 0; i < at.Length; i++) { at[i] -= middle; size += at[i].magnitude; } mesh.vertices = at; mesh.RecalculateBounds(); // spin around its own centre
            r.mesh = mesh; r.size = size / at.Length; r.age = 0f; r.speed = speed; r.piece.GetComponent<MeshFilter>().sharedMesh = mesh; r.piece.gameObject.SetActive(true);
            r.piece.SetPositionAndRotation(stone.TransformPoint(middle), stone.rotation); r.spin = (Vector3.Cross(Vector3.up, speed).normalized * 95f + Random.onUnitSphere * 30f) * tumble;
        }

        void Fall(Rubble r, float dt)
        {
            if (r.mesh == null) { return; }
            r.age += dt; if (r.age > Lasts) { r.piece.gameObject.SetActive(false); Object.Destroy(r.mesh); r.mesh = null; return; }
            r.speed += Vector3.down * (15f * dt); Vector3 at = r.piece.position + r.speed * dt; float rest = r.size * 0.62f - Mathf.Max(0f, r.age - Lasts + 0.8f) * 1.6f; // sinks away at the end
            if (at.y < rest) { at.y = rest; if (r.speed.y < 0f) { r.speed = new Vector3(r.speed.x * 0.45f, r.speed.y < -2f ? r.speed.y * -0.22f : 0f, r.speed.z * 0.45f); r.spin *= 0.4f; } }
            r.piece.SetPositionAndRotation(at, Quaternion.AngleAxis(r.spin.magnitude * dt, r.spin) * r.piece.rotation);
        }
    }
}
