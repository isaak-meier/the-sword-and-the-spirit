using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>The bright arc behind a cut. It follows the exact path of the blade, so it stays smooth at any frame rate.</summary>
    public class SlashTrail : MonoBehaviour
    {
        const int Steps = 44;
        const float FadeTime = 0.17f, Tip = 1.32f;

        readonly Vector3[] vertices = new Vector3[(Steps + 1) * 2];
        readonly Color[] colours = new Color[(Steps + 1) * 2];
        Mesh mesh; MeshRenderer view; Color colour;
        float age = 1f;

        public void Build(ArtSet art)
        {
            colour = art.slash;
            var uv = new Vector2[vertices.Length]; var kind = new Vector2[vertices.Length]; var triangles = new int[Steps * 6];
            for (int i = 0; i <= Steps; i++)
            {
                uv[i * 2] = new Vector2(i / (float)Steps, 0f); uv[i * 2 + 1] = new Vector2(i / (float)Steps, 1f);
                if (i == Steps) { break; }
                int a = i * 2, t = i * 6;
                triangles[t] = a; triangles[t + 1] = a + 1; triangles[t + 2] = a + 2; triangles[t + 3] = a + 2; triangles[t + 4] = a + 1; triangles[t + 5] = a + 3;
            }
            mesh = new Mesh { name = "Slash" }; mesh.MarkDynamic();
            mesh.vertices = vertices; mesh.colors = colours; mesh.SetUVs(0, uv); mesh.SetUVs(1, kind); mesh.triangles = triangles;
            view = Convert.Piece("Slash", mesh, art.effects, transform).GetComponent<MeshRenderer>();
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            view.enabled = false;
        }

        public void Draw(Sim sim, Vector3 eye, float dt)
        {
            float progress = sim.state == Sim.CUT ? sim.CutProgress() : -1f;
            if ((sim.weapon == Sim.SPEAR && sim.cut == Sim.THRUST) || sim.stabbing) { progress = -1f; } // the throw is a beam: see BowView
            float path = progress > 0f ? sim.BladePath(progress * sim.Active(sim.cut)) : 0f;
            if (progress > 0f && progress < 1.25f) { age = 0f; Trace(sim, path, eye); }
            else if (sim.freeze <= 0f) { age += dt; }

            view.enabled = age < FadeTime;
            if (!view.enabled) { return; }
            Color c = colour; c.a = 1f - age / FadeTime;
            for (int i = 0; i < colours.Length; i++) { colours[i] = c; }
            mesh.colors = colours;
        }

        void Trace(Sim sim, float now, Vector3 eye)
        {
            for (int i = 0; i <= Steps; i++)
            {
                float k = i / (float)Steps; // 0 = at the blade, 1 = the tail
                bool spear = sim.weapon == Sim.SPEAR; float tip = spear ? Sim.SPEAR_TIP : Tip;
                if (sim.cut == Sim.THRUST || (spear && sim.cut != Sim.OVERHEAD))
                {
                    Vector3 middle = sim.CutPoint(now, spear ? Mathf.Lerp(tip + 0.10f, tip - (sim.cut == Sim.STRIKE3 ? 1.7f : 1.0f) * now, k) : Mathf.Lerp(1.45f, -1.1f * now, k)).ToUnity();
                    Vector3 along = sim.CutPoint(now, 1f).ToUnity() - sim.CutPoint(now, 0f).ToUnity();
                    Vector3 across = Vector3.Cross(along, middle - eye).normalized * ((spear ? sim.cut == Sim.STRIKE3 ? 0.17f : 0.09f : 0.13f) * Mathf.Sin(Mathf.Sqrt(k) * Mathf.PI));
                    vertices[i * 2] = middle - across; vertices[i * 2 + 1] = middle + across;
                    continue;
                }
                float at = now * (1f - k);
                vertices[i * 2] = sim.CutPoint(at, Mathf.Lerp(sim.cut == Sim.STRIKE3 ? 0.28f : spear ? 0.85f : 0.45f, tip - 0.03f, Mathf.Pow(k, sim.cut == Sim.STRIKE3 ? 0.9f : 0.62f))).ToUnity();
                vertices[i * 2 + 1] = sim.CutPoint(at, tip).ToUnity();
            }
            mesh.vertices = vertices; mesh.RecalculateBounds();
        }
    }
}
