using System.Collections.Generic;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Builds small painted things out of round sticks and flat plates: arrows, the spear.</summary>
    public class PropBuilder
    {
        readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>(); readonly List<Color> lit = new List<Color>(); readonly List<Vector2> rg = new List<Vector2>(), b = new List<Vector2>(); readonly List<int> triangles = new List<int>();
        int Add(Vector3 p, Vector3 n, Color c, Color d) { at.Add(p); normal.Add(n); lit.Add(c); rg.Add(new Vector2(d.r, d.g)); b.Add(new Vector2(d.b, 0f)); return at.Count - 1; }

        public void Round(float[] z, float[] wide, Color c, Color d, int Sides = 6)
        {
            for (int i = 0; i + 1 < z.Length; i++) { for (int k = 0; k < Sides; k++) { Vector3 A = Turn(k), B = Turn(k + 1); int p = Add(A * wide[i] + Vector3.forward * z[i], A, c, d), q = Add(B * wide[i] + Vector3.forward * z[i], B, c, d), r = Add(A * wide[i + 1] + Vector3.forward * z[i + 1], A, c, d), s = Add(B * wide[i + 1] + Vector3.forward * z[i + 1], B, c, d); triangles.AddRange(new[] { p, q, r, q, s, r }); } }
            Vector3 Turn(int k) { float w = k * Mathf.PI * 2f / Sides; return new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f); }
        }

        // A feather, seen from both sides
        public void Vane(float turn, float from, float to, float high, Color c, Color d)
        {
            float w = turn * Mathf.Deg2Rad; Vector3 out_ = new Vector3(Mathf.Cos(w), Mathf.Sin(w), 0f), side = new Vector3(-out_.y, out_.x, 0f), root = out_ * 0.005f, top = out_ * high;
            for (int f = 0; f < 2; f++) { Vector3 n = f == 0 ? side : -side; int p = Add(root + Vector3.forward * from, n, c, d), q = Add(top + Vector3.forward * (from - 0.015f), n, c, d), r = Add(top + Vector3.forward * (to - 0.06f), n, c, d), s = Add(root + Vector3.forward * to, n, c, d); if (f == 0) { triangles.AddRange(new[] { p, r, q, p, s, r }); } else { triangles.AddRange(new[] { p, q, r, p, r, s }); } }
        }

        /// <summary>A blade along z, thickest down the middle and sharp at both sides. half = how far each edge is from the middle at each place</summary>
        public void Blade(float[] z, float[] half, float[] shift, float thick, Color c, Color d, Color edge, Color edgeDark)
        {
            for (int i = 0; i + 1 < z.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int face = -1; face <= 1; face += 2)
                    {
                        Strip(i, side, face, 0f, 0.62f, c, d); Strip(i, side, face, 0.62f, 1f, edge, edgeDark);
                    }
                }
            }
            Vector3 At(int i, int side, int face, float k) { float w = half[i], high = Mathf.Min(thick, w * 0.6f) * (k < 0.5f ? 1f : k < 0.9f ? 0.55f : 0f); return new Vector3(shift[i] + side * w * k, face * high, z[i]); }
            void Strip(int i, int side, int face, float k0, float k1, Color lit_, Color dark)
            {
                Vector3 a = At(i, side, face, k0), b_ = At(i, side, face, k1), c_ = At(i + 1, side, face, k0), e = At(i + 1, side, face, k1);
                Vector3 n = Vector3.Cross(c_ - a, b_ - a); if (n.sqrMagnitude < 1e-14f) { n = Vector3.Cross(c_ - e, b_ - e) * -1f; } if (n.sqrMagnitude < 1e-14f) { return; } n = n.normalized; bool turned = n.y * face < 0f; if (turned) { n = -n; }
                int p = Add(a, n, lit_, dark), q = Add(b_, n, lit_, dark), r = Add(c_, n, lit_, dark), s = Add(e, n, lit_, dark);
                if (turned) { triangles.AddRange(new[] { p, q, r, q, s, r }); } else { triangles.AddRange(new[] { p, r, q, q, r, s }); }
            }
        }

        public Mesh Done(string name) { var m = new Mesh { name = name }; m.vertices = at.ToArray(); m.normals = normal.ToArray(); m.colors = lit.ToArray(); m.SetUVs(0, new Vector2[at.Count]); m.SetUVs(1, rg.ToArray()); m.SetUVs(2, b.ToArray()); m.triangles = triangles.ToArray(); m.RecalculateBounds(); return m; }
    }
}
