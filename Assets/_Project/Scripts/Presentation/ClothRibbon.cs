using System.Collections.Generic;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>A strip of cloth that drags behind its anchor: scarf tails and sash ends.</summary>
    public class ClothRibbon
    {
        const int Smooth = 4; // drawn steps between two simulated points

        readonly Vector3[] points, before;
        readonly float spacing, startWidth, endWidth, phase;
        readonly Mesh mesh;
        readonly Vector3[] vertices, normals;
        Vector3 lastAnchor;
        bool ready;

        public ClothRibbon(string name, ArtSet art, Transform parent, int count, float spacing, float startWidth, float endWidth, bool stripes, float phase)
        {
            this.spacing = spacing; this.startWidth = startWidth; this.endWidth = endWidth; this.phase = phase;
            points = new Vector3[count]; before = new Vector3[count];
            int rows = (count - 1) * Smooth + 1;
            vertices = new Vector3[rows * 4]; normals = new Vector3[rows * 4];
            var lit = new Color[rows * 4]; var shadeRG = new Vector2[rows * 4]; var shadeB = new Vector2[rows * 4];
            var triangles = new List<int>();
            for (int r = 0; r < rows; r++)
            {
                float k = r / (rows - 1f);
                bool stripe = stripes && ((k > 0.84f && k < 0.89f) || (k > 0.92f && k < 0.96f));
                Color l = stripe ? art.stripe : art.cloth, s = stripe ? art.stripeShade : art.clothShade;
                for (int i = 0; i < 4; i++) { lit[r * 4 + i] = l; shadeRG[r * 4 + i] = new Vector2(s.r, s.g); shadeB[r * 4 + i] = new Vector2(s.b, 0f); }
                if (r == 0) { continue; }
                int a = (r - 1) * 4, b = r * 4; // columns 0,1 are the front, 2,3 the back
                triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1, a + 2, a + 3, b + 2, a + 3, b + 3, b + 2 });
            }
            mesh = new Mesh { name = name }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.normals = normals; mesh.colors = lit;
            mesh.SetUVs(0, new Vector2[rows * 4]); mesh.SetUVs(1, shadeRG); mesh.SetUVs(2, shadeB);
            mesh.SetTriangles(triangles, 0);
            Convert.Piece(name, mesh, art.prop, parent);
        }

        public void Update(Vector3 anchor, Vector3 side, Vector3 front, float dt)
        {
            if (!ready || (anchor - lastAnchor).sqrMagnitude > 4f)
            {
                for (int i = 0; i < points.Length; i++) { points[i] = before[i] = anchor - (front * 0.6f + Vector3.up * 0.8f).normalized * (spacing * i); }
                ready = true;
            }
            lastAnchor = anchor;
            if (dt > 0f)
            {
                float step = Mathf.Min(dt, 1f / 30f), keep = Mathf.Exp(-3.2f * step), time = Time.time;
                for (int i = 1; i < points.Length; i++)
                {
                    Vector3 velocity = (points[i] - before[i]) * keep;
                    before[i] = points[i];
                    float gust = 0.5f + 0.5f * Mathf.Sin(time * 1.3f + phase);
                    Vector3 wind = new Vector3(2.6f + 1.8f * gust, 0.6f * Mathf.Sin(time * 5.1f + phase + i * 0.9f), 0.9f * Mathf.Sin(time * 3.7f + phase + i * 0.7f));
                    points[i] += velocity + (Vector3.down * 5.5f + wind - front * 1.2f) * (step * step);
                }
            }
            points[0] = anchor;
            for (int pass = 0; pass < 3; pass++)
            {
                for (int i = 1; i < points.Length; i++)
                {
                    points[i] = points[i - 1] + (points[i] - points[i - 1]).normalized * spacing;
                    if (points[i].y < 0.04f) { points[i].y = 0.04f; }
                }
            }
            Rebuild(side);
        }

        void Rebuild(Vector3 side)
        {
            int rows = vertices.Length / 4;
            for (int r = 0; r < rows; r++)
            {
                float at = r / (float)Smooth; int i = Mathf.Min((int)at, points.Length - 2); float f = at - i;
                Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                Vector3 centre = 0.5f * (2f * p1 + (p2 - p0) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (f * f) + (3f * p1 - p0 - 3f * p2 + p3) * (f * f * f));
                Vector3 along = 0.5f * ((p2 - p0) + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (2f * f) + (3f * p1 - p0 - 3f * p2 + p3) * (3f * f * f));
                float twist = 22f * Mathf.Sin(at * 1.4f + phase + Time.time * 1.6f);
                Vector3 across = Quaternion.AngleAxis(twist, along) * Vector3.ProjectOnPlane(side, along).normalized;
                Vector3 face = Vector3.Cross(along, across).normalized;
                Vector3 half = across * Mathf.Lerp(startWidth, endWidth, r / (rows - 1f));
                vertices[r * 4] = vertices[r * 4 + 2] = centre - half; vertices[r * 4 + 1] = vertices[r * 4 + 3] = centre + half;
                normals[r * 4] = normals[r * 4 + 1] = face; normals[r * 4 + 2] = normals[r * 4 + 3] = -face;
            }
            mesh.vertices = vertices; mesh.normals = normals; mesh.RecalculateBounds();
        }
    }
}
