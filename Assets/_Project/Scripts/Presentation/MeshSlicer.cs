using System.Collections.Generic;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Cuts a painted model in two along a plane and closes the cut faces.</summary>
    public static class MeshSlicer
    {
        class Part
        {
            public readonly List<Vector3> at = new List<Vector3>(), normal = new List<Vector3>(); public readonly List<Color> lit = new List<Color>();
            public readonly List<Vector2> shadeRG = new List<Vector2>(), shadeB = new List<Vector2>(); public readonly List<int> triangles = new List<int>(); public int[] map;

            public int Add(Vector3 p, Vector3 n, Color c, Vector2 rg, Vector2 b) { at.Add(p); normal.Add(n); lit.Add(c); shadeRG.Add(rg); shadeB.Add(b); return at.Count - 1; }

            public Mesh Build(string name)
            {
                if (triangles.Count == 0) { return null; }
                var mesh = new Mesh { name = name }; if (at.Count > 65535) { mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; }
                mesh.vertices = at.ToArray(); mesh.normals = normal.ToArray(); mesh.colors = lit.ToArray(); mesh.SetUVs(0, new Vector2[at.Count]); mesh.SetUVs(1, shadeRG.ToArray()); mesh.SetUVs(2, shadeB.ToArray());
                mesh.triangles = triangles.ToArray(); mesh.RecalculateBounds(); return mesh;
            }
        }

        /// <summary>above = the side the normal points to. Either half is null if the plane misses.</summary>
        public static void Cut(Mesh mesh, Vector3 point, Vector3 normal, Color faceLit, Color faceShade, out Mesh above, out Mesh below)
        {
            normal = normal.normalized; Vector3[] at = mesh.vertices, normals = mesh.normals; Color[] lit = mesh.colors; int[] triangles = mesh.triangles;
            var rg = new List<Vector2>(); var b = new List<Vector2>(); mesh.GetUVs(1, rg); mesh.GetUVs(2, b);
            var side = new float[at.Length]; for (int i = 0; i < at.Length; i++) { side[i] = Vector3.Dot(at[i] - point, normal); }
            var top = new Part { map = Blank(at.Length) }; var bottom = new Part { map = Blank(at.Length) }; var rim = new List<Vector3>();

            int Keep(Part part, int i) { if (part.map[i] < 0) { part.map[i] = part.Add(at[i], normals[i], lit[i], rg[i], b[i]); } return part.map[i]; }
            int Split(Part part, int i, int j) { float k = side[i] / (side[i] - side[j]); return part.Add(Vector3.Lerp(at[i], at[j], k), Vector3.Lerp(normals[i], normals[j], k).normalized, Color.Lerp(lit[i], lit[j], k), rg[i] * (1f - k) + rg[j] * k, b[i] * (1f - k) + b[j] * k); }

            for (int t = 0; t < triangles.Length; t += 3)
            {
                int i = triangles[t], j = triangles[t + 1], k = triangles[t + 2]; bool a = side[i] >= 0f, c = side[j] >= 0f, d = side[k] >= 0f;
                if (a == c && c == d) { Part whole = a ? top : bottom; whole.triangles.Add(Keep(whole, i)); whole.triangles.Add(Keep(whole, j)); whole.triangles.Add(Keep(whole, k)); continue; }
                if (a == c) { int s = i; i = k; k = j; j = s; } else if (a == d) { int s = i; i = j; j = k; k = s; } // turn it so that i is alone on its side
                Part one = side[i] >= 0f ? top : bottom, two = side[i] >= 0f ? bottom : top;
                one.triangles.Add(Keep(one, i)); one.triangles.Add(Split(one, i, j)); one.triangles.Add(Split(one, i, k));
                int ij = Split(two, i, j), ik = Split(two, i, k), jj = Keep(two, j), kk = Keep(two, k);
                two.triangles.Add(ij); two.triangles.Add(jj); two.triangles.Add(kk); two.triangles.Add(ij); two.triangles.Add(kk); two.triangles.Add(ik);
                rim.Add(two.at[ij]); rim.Add(two.at[ik]);
            }
            Mend(rim);
            Close(top, rim, -normal, faceLit, faceShade); Close(bottom, rim, normal, faceLit, faceShade);
            above = top.Build(mesh.name); below = bottom.Build(mesh.name);
        }

        static int[] Blank(int n) { var map = new int[n]; for (int i = 0; i < n; i++) { map[i] = -1; } return map; }

        // Models can have small gaps, and then the outline of a cut is not one closed loop. Joins each loose end to the nearest other one.
        static void Mend(List<Vector3> rim)
        {
            var loose = new Dictionary<Vector3Int, Vector3>();
            foreach (Vector3 p in rim) { var key = new Vector3Int(Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f)); if (!loose.Remove(key)) { loose[key] = p; } }
            var ends = new List<Vector3>(loose.Values);
            while (ends.Count > 1)
            {
                int a = 0, b = 1; float nearest = float.MaxValue;
                for (int i = 0; i < ends.Count; i++) { for (int j = i + 1; j < ends.Count; j++) { float d = (ends[i] - ends[j]).sqrMagnitude; if (d < nearest) { nearest = d; a = i; b = j; } } }
                rim.Add(ends[a]); rim.Add(ends[b]); ends.RemoveAt(b); ends.RemoveAt(a);
            }
        }

        // Fills the outline in thin bands: in each band, whatever lies between the first and second edge, the third and fourth, and so on is stone.
        // That works for any shape, with notches and holes too.
        static void Close(Part part, List<Vector3> rim, Vector3 face, Color lit, Color shade)
        {
            if (rim.Count < 6 || part.triangles.Count == 0) { return; }
            Vector3 origin = rim[0], right = Vector3.Cross(face, Mathf.Abs(face.y) < 0.9f ? Vector3.up : Vector3.right).normalized, up = Vector3.Cross(right, face).normalized;
            var x = new float[rim.Count]; var y = new float[rim.Count]; for (int i = 0; i < rim.Count; i++) { x[i] = Vector3.Dot(rim[i] - origin, right); y[i] = Vector3.Dot(rim[i] - origin, up); }
            var level = new List<float>(y); level.Sort(); var edge = new List<int>(); var rg = new Vector2(shade.r, shade.g); var b = new Vector2(shade.b, 0f);
            float Across(int e, float h) { return x[e] + (x[e + 1] - x[e]) * Mathf.Clamp01((h - y[e]) / (y[e + 1] - y[e])); }
            for (int n = 0; n + 1 < level.Count; n++)
            {
                float low = level[n], high = level[n + 1], half = (low + high) * 0.5f; if (high - low < 0.00001f) { continue; }
                edge.Clear(); for (int e = 0; e < rim.Count; e += 2) { if ((y[e] < half) != (y[e + 1] < half)) { edge.Add(e); } }
                edge.Sort((p, q) => Across(p, half).CompareTo(Across(q, half)));
                for (int k = 0; k + 1 < edge.Count; k += 2)
                {
                    int Corner(int e, float h) { return part.Add(origin + right * Across(e, h) + up * h, face, lit, rg, b); }
                    int p = Corner(edge[k], low), q = Corner(edge[k], high), r = Corner(edge[k + 1], high), s = Corner(edge[k + 1], low);
                    if (Vector3.Dot(Vector3.Cross(up, right), face) < 0f) { int t = q; q = s; s = t; }
                    part.triangles.Add(p); part.triangles.Add(q); part.triangles.Add(r); part.triangles.Add(p); part.triangles.Add(r); part.triangles.Add(s);
                }
            }
        }
    }
}
