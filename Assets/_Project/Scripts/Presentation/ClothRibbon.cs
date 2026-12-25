using System.Collections.Generic;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>
    /// A strip of cloth that trails from the body: scarf tails and sash ends.
    /// Each segment turns toward where the air pushes it, later the further it is from the anchor. Nothing can build up speed, so it cannot go wild.
    /// </summary>
    public class ClothRibbon
    {
        const int Smooth = 4;            // drawn steps between two points
        const float Tick = 1f / 120f;    // cloth moves in fixed steps, so it looks the same at any frame rate

        readonly Vector3[] points, before, along, spin, across;
        readonly float spacing, startWidth, endWidth, phase;
        readonly Mesh mesh; readonly GameObject body;
        readonly Vector3[] vertices, normals;
        Vector3 lastAnchor, drift; float bank, clock; bool ready;

        public ClothRibbon(string name, ArtSet art, Transform parent, int count, float spacing, float startWidth, float endWidth, bool stripes, float phase)
        {
            this.spacing = spacing; this.startWidth = startWidth; this.endWidth = endWidth; this.phase = phase;
            points = new Vector3[count]; before = new Vector3[count]; along = new Vector3[count]; spin = new Vector3[count]; across = new Vector3[count];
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
            body = Convert.Piece(name, mesh, art.prop, parent).gameObject;
        }

        /// <summary>Hidden cloth starts afresh when it is shown again.</summary>
        public void Show(bool on) { if (body.activeSelf == on) { return; } body.SetActive(on); if (!on) { ready = false; } }

        /// <param name="side">which way the cloth's width runs where it is attached</param>
        /// <param name="outward">away from the body at the anchor; the cloth never crosses back through it</param>
        public void Update(Vector3 anchor, Vector3 side, Vector3 outward, float dt)
        {
            if (!ready || (anchor - lastAnchor).sqrMagnitude > 9f)
            {
                Vector3 hang = (outward * 0.5f + Vector3.down).normalized; drift = Vector3.zero; lastAnchor = anchor;
                for (int i = 0; i < points.Length; i++) { along[i] = hang; spin[i] = Vector3.zero; across[i] = side; points[i] = before[i] = anchor + hang * (spacing * i); }
                ready = true;
            }
            if (dt > 0f)
            {
                drift = Vector3.Lerp(drift, Vector3.ClampMagnitude((anchor - lastAnchor) / dt, 22f), 1f - Mathf.Exp(-14f * dt));
                bank = Mathf.Min(bank + dt, 0.1f);
                while (bank >= Tick) { Step(outward); bank -= Tick; }
            }
            lastAnchor = anchor;
            // The anchor moves every frame; the shape is blended between fixed steps and hung from it.
            float blend = bank / Tick; Vector3 at = anchor;
            for (int i = 0; i < points.Length; i++)
            {
                if (i > 0) { at += Vector3.Slerp(before[i], along[i], blend) * spacing; at.y = Mathf.Max(at.y, 0.03f); }
                points[i] = at;
            }
            Rebuild(side);
        }

        void Step(Vector3 outward)
        {
            clock += Tick;
            float speed = drift.magnitude, flutter = Mathf.Clamp01(speed / 9f), gust = 0.5f + 0.5f * Mathf.Sin(clock * 0.9f + phase);
            Vector3 air = new Vector3(1.3f + 0.9f * gust, 0f, 0.35f) - drift; // a light breeze, plus the wind of his own movement
            for (int i = 1; i < along.Length; i++)
            {
                float down = (float)i / along.Length; before[i] = along[i];
                Vector3 want = Vector3.down * 4.6f + air + outward * (2.2f * (1f - down));
                // Ripples run from the anchor to the tip, faster and wider in more wind
                Vector3 flat = Vector3.Cross(want, Vector3.up); flat = flat.sqrMagnitude > 0.01f ? flat.normalized : Vector3.right;
                Vector3 lift = Vector3.Cross(flat, want).normalized;
                float wave = clock * (3.2f + 9f * flutter) - i * 0.95f + phase, size = want.magnitude * (0.10f + 0.12f * flutter) * (0.35f + down);
                want += lift * (Mathf.Sin(wave) * size) + flat * (Mathf.Sin(wave * 0.73f + 1.7f) * size * 0.7f);
                float inward = Vector3.Dot(want, outward); if (inward < 0f) { want -= outward * (inward * (1f - 0.5f * down)); }
                want.Normalize();
                Vector3 goal = Vector3.Slerp(want, along[i - 1], i == 1 ? 0f : 0.35f); // stiffness: follow the segment above
                // A damped spring that settles without bouncing. Further down the strip it is softer, so the tip arrives last.
                float pull = Mathf.Lerp(17f, 8.5f, down);
                spin[i] += ((goal - along[i]) * (pull * pull) - spin[i] * (2f * pull)) * Tick;
                along[i] = (along[i] + spin[i] * Tick).normalized;
                spin[i] -= along[i] * Vector3.Dot(spin[i], along[i]);
            }
        }

        void Rebuild(Vector3 side)
        {
            // Carry the width direction down the strip from the anchor, so it bends but never flips over.
            Vector3 wide = side;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 line = points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)];
                Vector3 flat = Vector3.ProjectOnPlane(wide, line);
                if (flat.sqrMagnitude < 0.02f) { flat = Vector3.ProjectOnPlane(across[i], line); }
                wide = flat.normalized;
                across[i] = wide;
            }
            int rows = vertices.Length / 4;
            for (int r = 0; r < rows; r++)
            {
                float at = r / (float)Smooth; int i = Mathf.Min((int)at, points.Length - 2); float f = at - i;
                Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                Vector3 centre = 0.5f * (2f * p1 + (p2 - p0) * f + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (f * f) + (3f * p1 - p0 - 3f * p2 + p3) * (f * f * f));
                Vector3 line = 0.5f * ((p2 - p0) + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (2f * f) + (3f * p1 - p0 - 3f * p2 + p3) * (3f * f * f));
                Vector3 half = Vector3.ProjectOnPlane(Vector3.Lerp(across[i], across[i + 1], f), line).normalized;
                Vector3 face = Vector3.Cross(line, half).normalized;
                half *= Mathf.Lerp(startWidth, endWidth, r / (rows - 1f));
                vertices[r * 4] = vertices[r * 4 + 2] = centre - half; vertices[r * 4 + 1] = vertices[r * 4 + 3] = centre + half;
                normals[r * 4] = normals[r * 4 + 1] = face; normals[r * 4 + 2] = normals[r * 4 + 3] = -face;
            }
            mesh.vertices = vertices; mesh.normals = normals; mesh.RecalculateBounds();
        }
    }
}
