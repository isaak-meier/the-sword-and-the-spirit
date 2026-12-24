using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Shapes PaintedEffects.shader knows how to draw.</summary>
    public enum Glow { Streak = 1, Dust = 2, Flash = 3, MagicCircle = 4, Soft = 5, Shockwave = 6, Beam = 7 }

    /// <summary>A pool of glowing quads redrawn every frame: magic circles, stars in flight, light on fingertips.</summary>
    public class GlowSheet
    {
        readonly Vector3[] vertices; readonly Color[] colours; readonly Vector2[] kinds;
        readonly Mesh mesh; int used; Vector3 right, up, eye;

        public GlowSheet(string name, ArtSet art, Transform parent, int most)
        {
            vertices = new Vector3[most * 4]; colours = new Color[most * 4]; kinds = new Vector2[most * 4];
            var uv = new Vector2[most * 4]; var triangles = new int[most * 6];
            for (int i = 0; i < most; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(0, 0); uv[v + 1] = new Vector2(0, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, 0);
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2; triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
            }
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(0, uv); mesh.SetUVs(1, kinds); mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 400f);
            Convert.Piece(name, mesh, art.effects, parent).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public void Begin(Transform view) { used = 0; right = view.right; up = view.up; eye = view.position; }

        public void End()
        {
            for (int i = used * 4; i < vertices.Length; i++) { vertices[i] = Vector3.zero; }
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(1, kinds);
        }

        /// <summary>Always faces the camera.</summary>
        public void Billboard(Vector3 at, float size, Color colour, float strength, Glow kind, float seed = 0f) { Quad(at, right * size, up * size, colour, strength, kind, seed); }

        /// <summary>Lies on a surface; a and b are its two half-widths.</summary>
        public void Flat(Vector3 at, Vector3 a, Vector3 b, Color colour, float strength, Glow kind, float spin) { Quad(at, a, b, colour, strength, kind, spin); }

        /// <summary>A straight beam of light, as wide at one end as at the other.</summary>
        public void Beam(Vector3 from, Vector3 to, float width, Color colour, float strength, float seed)
        {
            Vector3 along = (to - from) * 0.5f, middle = from + along; Quad(middle, along, Vector3.Cross(along, middle - eye).normalized * width, colour, strength, Glow.Beam, seed);
        }

        public void Streak(Vector3 from, Vector3 to, float width, Color colour, float strength)
        {
            Vector3 along = (to - from) * 0.5f, middle = from + along;
            Quad(middle, along, Vector3.Cross(along, middle - eye).normalized * width, colour, strength, Glow.Streak, 0f);
        }

        void Quad(Vector3 at, Vector3 a, Vector3 b, Color colour, float strength, Glow kind, float seed)
        {
            if (used * 4 >= vertices.Length || strength <= 0.003f) { return; }
            int v = used * 4; used++; colour.a = Mathf.Clamp01(strength);
            vertices[v] = at - a - b; vertices[v + 1] = at - a + b; vertices[v + 2] = at + a + b; vertices[v + 3] = at + a - b;
            for (int k = 0; k < 4; k++) { colours[v + k] = colour; kinds[v + k] = new Vector2((float)kind, seed); }
        }
    }
}
