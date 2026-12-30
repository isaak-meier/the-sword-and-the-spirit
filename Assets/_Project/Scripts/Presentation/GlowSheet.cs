using System.Collections.Generic;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Shapes PaintedEffects.shader knows how to draw.</summary>
    public enum Glow { Streak = 1, Dust = 2, Flash = 3, MagicCircle = 4, Soft = 5, Shockwave = 6, Beam = 7 }

    /// <summary>A pool of glowing quads redrawn every frame: magic circles, stars in flight, light on fingertips.</summary>
    public class GlowSheet
    {
        enum Way { Lies, Faces, Along } // on a surface, always towards the eye, or a line that turns its broad side to the eye
        struct Bit { public Vector3 at, a, b; public float width; public Color colour; public Vector2 kind; public Way way; public int seen; }

        readonly Bit[] bits; readonly Vector3[] vertices; readonly Color[] colours; readonly Vector2[] kinds; readonly List<Mesh> meshes = new List<Mesh>();
        readonly string name; readonly Material ink; readonly Transform parent; Audience eyes; int used, seen;

        public GlowSheet(string name, ArtSet art, Transform parent, int most)
        {
            this.name = name; ink = art.effects; this.parent = parent; bits = new Bit[most]; vertices = new Vector3[most * 4]; colours = new Color[most * 4]; kinds = new Vector2[most * 4]; Another();
        }

        // Everyone gets a sheet of their own, because it faces them
        void Another()
        {
            int most = bits.Length; var uv = new Vector2[most * 4]; var triangles = new int[most * 6];
            for (int i = 0; i < most; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(0, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = name }; mesh.MarkDynamic(); mesh.vertices = new Vector3[most * 4]; mesh.colors = colours; mesh.SetUVs(0, uv); mesh.SetUVs(1, kinds); mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f); Transform piece = Convert.Piece(name, mesh, ink, parent);
            piece.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; piece.gameObject.layer = Audience.Only(meshes.Count); meshes.Add(mesh);
        }

        public void Begin(Audience audience) { used = 0; eyes = audience; seen = Audience.Everyone; while (meshes.Count < audience.Count) { Another(); } }

        /// <summary>Everything drawn from here on is only for these people. See Viewer.Bit</summary>
        public void For(int viewers) { seen = viewers; }
        public void ForAll() { seen = Audience.Everyone; }

        public void End()
        {
            foreach (Viewer viewer in eyes)
            {
                Vector3 right = viewer.eye.right, up = viewer.eye.up, eye = viewer.eye.position;
                for (int i = 0; i < used; i++)
                {
                    ref Bit q = ref bits[i]; int v = i * 4; if ((q.seen & viewer.Bit) == 0) { vertices[v] = vertices[v + 1] = vertices[v + 2] = vertices[v + 3] = Vector3.zero; continue; }
                    Vector3 a = q.a, b = q.b; if (q.way == Way.Faces) { a = right * q.width; b = up * q.width; } else if (q.way == Way.Along) { b = Vector3.Cross(a, q.at - eye).normalized * q.width; }
                    vertices[v] = q.at - a - b; vertices[v + 1] = q.at - a + b; vertices[v + 2] = q.at + a + b; vertices[v + 3] = q.at + a - b;
                    for (int k = 0; k < 4; k++) { colours[v + k] = q.colour; kinds[v + k] = q.kind; }
                }
                System.Array.Clear(vertices, used * 4, vertices.Length - used * 4); Mesh mesh = meshes[viewer.index]; mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(1, kinds);
            }
        }

        /// <summary>Always faces the camera.</summary>
        public void Billboard(Vector3 at, float size, Color colour, float strength, Glow kind, float seed = 0f) { Add(Way.Faces, at, Vector3.zero, Vector3.zero, size, colour, strength, kind, seed); }

        /// <summary>Lies on a surface; a and b are its two half-widths.</summary>
        public void Flat(Vector3 at, Vector3 a, Vector3 b, Color colour, float strength, Glow kind, float spin) { Add(Way.Lies, at, a, b, 0f, colour, strength, kind, spin); }

        /// <summary>A straight beam of light, as wide at one end as at the other.</summary>
        public void Beam(Vector3 from, Vector3 to, float width, Color colour, float strength, float seed) { Vector3 along = (to - from) * 0.5f; Add(Way.Along, from + along, along, Vector3.zero, width, colour, strength, Glow.Beam, seed); }

        public void Streak(Vector3 from, Vector3 to, float width, Color colour, float strength) { Vector3 along = (to - from) * 0.5f; Add(Way.Along, from + along, along, Vector3.zero, width, colour, strength, Glow.Streak, 0f); }

        void Add(Way way, Vector3 at, Vector3 a, Vector3 b, float width, Color colour, float strength, Glow kind, float seed)
        {
            if (used >= bits.Length || strength <= 0.003f || seen == 0) { return; } colour.a = Mathf.Clamp01(strength);
            bits[used++] = new Bit { way = way, at = at, a = a, b = b, width = width, colour = colour, kind = new Vector2((float)kind, seed), seen = seen };
        }
    }
}
