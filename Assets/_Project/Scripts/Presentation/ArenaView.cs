using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Builds the stone arena around the simulation's pillars and wall, and hangs the sandbag.</summary>
    public class ArenaView : MonoBehaviour
    {
        const float WallRadius = 15.4f, BagLength = 1.44f, BagWidth = 0.74f, SkySize = 180f;
        static readonly int[] BannerPillars = { 0, 2, 4, 6 };

        Transform sandbag, rope, sky;
        Material bagMaterial;

        public void Build(Sim sim, ArtSet art)
        {
            Convert.Piece("Floor", FloorMesh(70f), art.floor, transform);
            sky = Convert.Piece("Sky", DomeMesh(), art.sky, transform);
            sky.localScale = Vector3.one * SkySize;
            sky.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            for (int i = 0; i < Sim.PILLARS; i++)
            {
                Transform pillar = Convert.Piece("Pillar " + (i + 1), art.pillars[i], art.stone, transform);
                pillar.SetPositionAndRotation(new Vector3(sim.PillarX(i), 0f, sim.PillarZ(i)), Quaternion.Euler(0f, 22.5f + 45f * i, 0f));
            }
            foreach (int i in BannerPillars)
            {
                Vector3 outward = new Vector3(sim.PillarX(i), 0f, sim.PillarZ(i)).normalized;
                Transform banner = Convert.Piece("Banner", art.banner, art.bannerCloth, transform);
                banner.SetPositionAndRotation(outward * (Sim.PILLAR_RING - 0.84f) + Vector3.up * 6.3f, Quaternion.LookRotation(-outward));
            }
            for (int i = 0; i < 32; i++)
            {
                Transform wall = Convert.Piece("Wall", i % 4 == 0 ? art.wallTall : art.wallLow, art.stone, transform);
                Quaternion turn = Quaternion.Euler(0f, 11.25f * (i + 0.5f), 0f);
                wall.SetPositionAndRotation(turn * Vector3.forward * WallRadius, turn * Quaternion.Euler(0f, i % 2 * 180f, 0f));
            }
            var random = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float angle = (float)random.NextDouble() * 360f, size = 0.35f + 0.9f * (float)random.NextDouble(), radius = 13.6f + 0.9f * (float)random.NextDouble();
                Transform stone = Convert.Piece("Rubble", art.rubble, art.stone, transform);
                stone.SetPositionAndRotation(Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius + Vector3.up * (0.08f * size), Quaternion.Euler(0f, angle * 7f, 0f));
                stone.localScale = Vector3.one * size;
            }

            bagMaterial = new Material(art.prop);
            sandbag = Convert.Piece("Sandbag", art.sandbag, bagMaterial, transform);
            rope = Convert.Piece("Rope", art.rope, art.prop, transform);
            Vector3 hook = new Vector3(0f, 6.5f, 0f);
            foreach (int i in new[] { 0, 4 }) // slung between two tall pillars
            {
                Transform line = Convert.Piece("Rope", art.rope, art.prop, transform);
                Stretch(line, hook, new Vector3(sim.PillarX(i) * 0.93f, 7.15f, sim.PillarZ(i) * 0.93f), Vector3.up);
            }
        }

        public void Draw(Sim sim, Vector3 eye)
        {
            sky.position = eye;
            Bone bag = sim.bones[sim.boneCount - 3], line = sim.bones[sim.boneCount - 1];
            Stretch(sandbag, bag.a.ToUnity(), bag.b.ToUnity(), bag.up.ToUnity());
            float fat = bag.w / BagWidth;
            sandbag.localScale = new Vector3(fat, fat, (bag.b.ToUnity() - bag.a.ToUnity()).magnitude / BagLength);
            Stretch(rope, line.a.ToUnity(), line.b.ToUnity(), Vector3.forward);
            bagMaterial.SetFloat("_Glow", sim.bagState == 1 ? 0.55f + 0.25f * Mathf.Sin(Time.time * 40f) : 0f); // about to swing at you
        }

        static void Stretch(Transform piece, Vector3 from, Vector3 to, Vector3 up)
        {
            piece.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, up));
            piece.localScale = new Vector3(1f, 1f, (to - from).magnitude);
        }

        static Mesh FloorMesh(float half)
        {
            var mesh = new Mesh { name = "Floor" };
            mesh.vertices = new[] { new Vector3(-half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half), new Vector3(half, 0, -half) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            Color lit = new Color32(0xE5, 0x94, 0x68, 255), shade = new Color32(0x96, 0x53, 0x6A, 255);
            mesh.colors = new[] { lit, lit, lit, lit };
            Vector2 rg = new Vector2(shade.r, shade.g), b = new Vector2(shade.b, 0f);
            mesh.SetUVs(0, new Vector2[4]); mesh.SetUVs(1, new[] { rg, rg, rg, rg }); mesh.SetUVs(2, new[] { b, b, b, b });
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return mesh;
        }

        // Inside of a ball. u = compass angle, v = height, matching the painted sky picture.
        static Mesh DomeMesh()
        {
            const int Around = 96, Up = 32; const float Low = -0.2f, High = Mathf.PI * 0.5f;
            var vertices = new Vector3[(Around + 1) * (Up + 1)]; var uv = new Vector2[vertices.Length]; var triangles = new int[Around * Up * 6];
            for (int j = 0, n = 0; j <= Up; j++)
            {
                for (int i = 0; i <= Around; i++, n++)
                {
                    float yaw = i / (float)Around * Mathf.PI * 2f - Mathf.PI, height = Mathf.Lerp(Low, High, j / (float)Up);
                    vertices[n] = new Vector3(Mathf.Sin(yaw) * Mathf.Cos(height), Mathf.Sin(height), Mathf.Cos(yaw) * Mathf.Cos(height));
                    uv[n] = new Vector2(i / (float)Around, j / (float)Up);
                }
            }
            for (int j = 0, n = 0; j < Up; j++)
            {
                for (int i = 0; i < Around; i++, n += 6)
                {
                    int a = j * (Around + 1) + i, b = a + Around + 1;
                    triangles[n] = a; triangles[n + 1] = b; triangles[n + 2] = a + 1; triangles[n + 3] = a + 1; triangles[n + 4] = b; triangles[n + 5] = b + 1;
                }
            }
            return new Mesh { name = "Sky dome", vertices = vertices, uv = uv, triangles = triangles };
        }
    }
}
