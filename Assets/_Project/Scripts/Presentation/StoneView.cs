using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The mages' stones and the arena's columns, and what is left of them when the sword goes through.</summary>
    public class StoneView
    {
        class Rubble { public Transform piece; public Vector3 speed, spin; public float age = 99f, size; public Mesh mesh; }
        class Falling { public Transform piece; public Mesh mesh; public Topple last; }

        const float Lasts = 3.2f;
        static readonly Color CutLit = new Color32(0xFF, 0xDC, 0xB0, 255), CutShade = new Color32(0xB9, 0x7C, 0x88, 255);

        readonly Transform[] stones, banners; readonly Mesh[] whole; readonly bool[] changed, stretched; readonly float[] tall; readonly Vector3[] slid; readonly Rubble[] rubble = new Rubble[40]; readonly Falling[] falling;
        readonly ArtSet art, enemy; int next;

        public StoneView(Sim sim, ArtSet art, ArtSet enemy, Transform parent)
        {
            this.art = art; this.enemy = enemy; int count = sim.stones.Length; stones = new Transform[count]; banners = new Transform[count]; whole = new Mesh[count]; changed = new bool[count]; stretched = new bool[count]; tall = new float[count]; slid = new Vector3[count]; Mesh raised = Short(art.pillars[0]);
            for (int i = 0; i < count; i++)
            {
                bool column = i >= Sim.COLUMN; whole[i] = column ? Whole(Object.Instantiate(art.pillars[i - Sim.COLUMN])) : raised; stones[i] = Convert.Piece(column ? "Column " + (i - Sim.COLUMN + 1) : "Raised stone", whole[i], art.stone, parent);
                if (!column || (i - Sim.COLUMN) % 2 != 0) { continue; } // every other column carries a banner
                banners[i] = Convert.Piece("Banner", art.banner, art.bannerCloth, stones[i]); Hang(sim, i);
            }
            for (int i = 0; i < rubble.Length; i++) { rubble[i] = new Rubble { piece = Convert.Piece("Rubble", null, art.prop, parent) }; rubble[i].piece.gameObject.SetActive(false); }
            falling = new Falling[sim.topples.Length]; for (int i = 0; i < falling.Length; i++) { falling[i] = new Falling { piece = Convert.Piece("Falling column", null, art.stone, parent) }; falling[i].piece.gameObject.SetActive(false); }
        }

        void Hang(Sim sim, int i)
        {
            Vector3 inward = -new Vector3(sim.stones[i].x, 0f, sim.stones[i].z).normalized; Quaternion back = Quaternion.Inverse(Quaternion.Euler(0f, sim.StoneYaw(i), 0f));
            banners[i].SetParent(stones[i], false); banners[i].localPosition = back * (inward * 0.84f) + Vector3.up * 6.3f; banners[i].localRotation = back * Quaternion.LookRotation(inward); banners[i].gameObject.SetActive(true);
        }

        // Pillars have no underside because nobody sees it. A stone that gets cut open needs one, or you look straight inside.
        static Mesh Whole(Mesh open)
        {
            float floor = float.MaxValue; foreach (Vector3 p in open.vertices) { floor = Mathf.Min(floor, p.y); }
            MeshSlicer.Cut(open, new Vector3(0f, floor + 0.04f, 0f), Vector3.up, CutLit, CutShade, out Mesh closed, out Mesh scrap); Object.Destroy(open); Object.Destroy(scrap); return closed;
        }

        // The mage's stone is a column of the arena without its middle: the foot and the square top, joined where two courses of blocks meet
        static Mesh Short(Mesh tall)
        {
            const float From = 2.1f, To = 6.3f, Tall = 7.42f; Mesh all = Whole(Object.Instantiate(tall));
            MeshSlicer.Cut(all, Vector3.up * From, Vector3.up, CutLit, CutShade, out Mesh above, out Mesh foot); MeshSlicer.Cut(above, Vector3.up * To, Vector3.up, CutLit, CutShade, out Mesh head, out Mesh middle);
            Move(head, p => new Vector3(p.x * 1.06f, p.y - (To - From), p.z * 1.06f)); Mesh joined = Join(head, foot); float high = Sim.STONE_H / (Tall - (To - From)); Move(joined, p => new Vector3(p.x * 0.85f, p.y * high, p.z * 0.85f));
            Object.Destroy(all); Object.Destroy(above); Object.Destroy(middle); joined.name = "Raised stone"; return joined;
        }

        static void Move(Mesh mesh, System.Func<Vector3, Vector3> to) { Vector3[] at = mesh.vertices; for (int i = 0; i < at.Length; i++) { at[i] = to(at[i]); } mesh.vertices = at; mesh.RecalculateBounds(); }

        static Mesh Join(Mesh a, Mesh b)
        {
            var mesh = new Mesh { name = a.name }; mesh.CombineMeshes(new[] { new CombineInstance { mesh = a }, new CombineInstance { mesh = b } }, true, false); Object.Destroy(a); Object.Destroy(b); return mesh;
        }

        public void Draw(Sim sim, GlowSheet glow, float dt)
        {
            for (int i = 0; i < sim.sliceCount; i++) { Slice(sim, sim.slices[i]); }
            sim.sliceCount = 0;
            if (sim.rival != null) { for (int i = 0; i < sim.rival.sliceCount; i++) { Slice(sim, sim.rival.slices[i]); } sim.rival.sliceCount = 0; }
            for (int i = 0; i < stones.Length; i++) { DrawStone(sim, i, glow); }
            for (int i = 0; i < falling.Length; i++) { DrawFalling(sim, i); }
            if (sim.freeze > 0f) { dt *= 0.1f; }
            foreach (Rubble r in rubble) { Fall(r, dt); }
        }

        void DrawStone(Sim sim, int i, GlowSheet glow)
        {
            float up = sim.StoneUp(i); bool seen = up > 0.01f, column = i >= Sim.COLUMN; if (stones[i].gameObject.activeSelf != seen) { stones[i].gameObject.SetActive(seen); }
            Stone s = sim.stones[i];
            float high = column || s.tall <= 0f ? 1f : s.tall; if (seen && s.cuts == 0 && (tall[i] > 0f ? tall[i] : 1f) != high) { Mesh mesh = Object.Instantiate(whole[i]); Move(mesh, p => new Vector3(p.x, p.y * high, p.z)); Shape(i, mesh); stretched[i] = true; tall[i] = high; slid[i] = Vector3.zero; if (high == 1f) { Shape(i, whole[i]); stretched[i] = false; } } // a pillar as tall as she wanted it
            if (s.cuts == 0 && changed[i] && !stretched[i]) { Shape(i, whole[i]); slid[i] = Vector3.zero; tall[i] = 1f; }
            if (s.cuts == 0 && banners[i] != null && banners[i].parent != stones[i]) { Hang(sim, i); }
            if (!seen) { return; }
            float time = Time.time; bool moving = column ? up < 0.999f : s.age < 0.35f || s.sink > 0f; float jolt = moving ? 0.02f * Mathf.Sin(time * 90f) : 0f;
            stones[i].SetPositionAndRotation(new Vector3(s.x + jolt, (up - 1f) * (s.top + 0.6f), s.z), Quaternion.Euler(0f, sim.StoneYaw(i), 0f)); if (column) { return; }
            float r = 1.3f + s.age; glow.Flat(new Vector3(s.x, 0.05f, s.z), Vector3.right * r, Vector3.forward * r, (i < Sim.OURS ? art : enemy).spells[Sim.STONE], Mathf.Clamp01(1f - s.age / 0.9f), Glow.MagicCircle, time * 2f);
        }

        // Gives a stone a new shape, and throws the old one away unless it is the original
        void Shape(int i, Mesh mesh)
        {
            MeshFilter shape = stones[i].GetComponent<MeshFilter>(); Mesh old = shape.sharedMesh; shape.sharedMesh = mesh; stretched[i] = false; if (changed[i] && old != mesh) { Object.Destroy(old); } changed[i] = mesh != whole[i];
        }

        void Slice(Sim sim, Slice s)
        {
            Transform stone = stones[s.stone]; Mesh old = stone.GetComponent<MeshFilter>().sharedMesh;
            Vector3 push = s.push.ToUnity(), normal = s.normal.ToUnity(), point = stone.InverseTransformPoint(s.at.ToUnity()), across = Quaternion.Inverse(stone.rotation) * normal;
            // Slices through slices leave ragged faces, so when a column finally falls the original is cut instead, and its top put where it had slid to
            Vector3 moved = slid[s.stone]; bool falls = s.topple >= 0 && moved != Vector3.zero;
            MeshSlicer.Cut(falls ? whole[s.stone] : old, point, across, CutLit, CutShade, out Mesh above, out Mesh below);
            if (falls) { if (above != null) { Move(above, p => p + moved); } slid[s.stone] = Vector3.zero; }
            if (s.still && above != null && below != null) // cut right through: the top slides a hand's width and stops, with a dark line under it
            {
                Vector3 slide = Vector3.ProjectOnPlane(Quaternion.Inverse(stone.rotation) * push, across).normalized * 0.15f + across * 0.035f; slid[s.stone] += slide; Move(above, p => p + slide); Shape(s.stone, Join(above, below)); return;
            }
            if (above != null) { if (s.whole) { Crumble(above, stone, push + normal * 1.6f); } else if (s.topple >= 0) { Tip(sim, s, above); } else { Throw(above, stone, push + normal * 1.5f + Vector3.up * 0.8f, 1f); } }
            if (s.whole) { if (below != null) { Crumble(below, stone, push * 0.5f - normal * 1.4f); } Shape(s.stone, whole[s.stone]); }
            else if (below != null) { Shape(s.stone, below); }
        }

        // ---- A column coming down ----
        void Tip(Sim sim, Slice s, Mesh mesh)
        {
            Falling f = falling[s.topple]; if (f.mesh != null) { Shatter(f); }
            f.mesh = mesh; f.last = sim.topples[s.topple]; f.piece.GetComponent<MeshFilter>().sharedMesh = mesh; f.piece.gameObject.SetActive(true); f.piece.SetPositionAndRotation(stones[s.stone].position, stones[s.stone].rotation);
            Transform banner = banners[s.stone]; if (banner != null && banner.parent == stones[s.stone] && s.at.y < 6f) { banner.SetParent(f.piece, true); }
        }

        void DrawFalling(Sim sim, int i)
        {
            Falling f = falling[i]; if (f.mesh == null) { return; }
            Topple t = sim.topples[i]; if (!t.on || t.stone != f.last.stone) { if (sim.Tipped(f.last) > 60f) { Shatter(f); } else { Clear(f); } return; } f.last = t;
            // It turns over its own edge, then slides off the stump and lies down
            Vector3 way = t.way.ToUnity(), foot = new Vector3(sim.stones[t.stone].x, 0f, sim.stones[t.stone].z), edge = way * 0.55f + Vector3.up * t.high; float angle = sim.Tipped(t), off = Mathf.SmoothStep(0f, 1f, (angle - 30f) / 60f);
            Quaternion turn = Quaternion.AngleAxis(angle, Vector3.Cross(Vector3.up, way)); Vector3 pivot = foot + way * (0.55f + 0.5f * off) + Vector3.up * Mathf.Lerp(t.high, 0.25f, off);
            f.piece.SetPositionAndRotation(pivot - turn * edge, turn * Quaternion.Euler(0f, sim.StoneYaw(t.stone), 0f));
        }

        // Hits the ground and breaks into drums
        void Shatter(Falling f)
        {
            Mesh rest = f.mesh; f.mesh = null; float from = f.last.high, length = f.last.length; int parts = Mathf.Clamp(Mathf.RoundToInt(length / 1.3f), 2, 5); Vector3 way = f.last.way.ToUnity();
            for (int n = 1; n <= parts && rest != null; n++)
            {
                Mesh drum = rest; rest = null; if (n < parts) { Mesh all = drum; MeshSlicer.Cut(all, Vector3.up * (from + length * n / parts), (Vector3.up + Random.insideUnitSphere * 0.5f).normalized, CutLit, CutShade, out rest, out drum); Object.Destroy(all); }
                if (drum != null) { Throw(drum, f.piece, way * Random.Range(0.4f, 1.6f) + Random.insideUnitSphere * 1.3f + Vector3.up * Random.Range(1.2f, 2.6f), 0.8f); }
            }
            Clear(f);
        }

        void Clear(Falling f)
        {
            foreach (Transform banner in banners) { if (banner != null && banner.parent == f.piece) { banner.gameObject.SetActive(false); banner.SetParent(f.piece.parent, false); } }
            if (f.mesh != null) { Object.Destroy(f.mesh); f.mesh = null; } f.piece.gameObject.SetActive(false);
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
