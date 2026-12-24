using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>One moment of a hand: where it is in front of the eyes, which way it turns, and how far each finger curls.</summary>
    public struct HandPose
    {
        public Vector3 at, turn;                              // metres and degrees, relative to the camera
        public float index, middle, ring, little, thumb;      // 0 = straight, 1 = closed

        public HandPose(float x, float y, float z, float pitch, float yaw, float roll, float index, float middle, float ring, float little, float thumb)
        {
            at = new Vector3(x, y, z); turn = new Vector3(pitch, yaw, roll);
            this.index = index; this.middle = middle; this.ring = ring; this.little = little; this.thumb = thumb;
        }

        public static HandPose Mix(HandPose a, HandPose b, float k)
        {
            return new HandPose
            {
                at = Vector3.Lerp(a.at, b.at, k), turn = Vector3.Lerp(a.turn, b.turn, k), index = Mathf.Lerp(a.index, b.index, k), middle = Mathf.Lerp(a.middle, b.middle, k),
                ring = Mathf.Lerp(a.ring, b.ring, k), little = Mathf.Lerp(a.little, b.little, k), thumb = Mathf.Lerp(a.thumb, b.thumb, k)
            };
        }
    }

    /// <summary>A first-person hand: one smooth model whose skin follows fifteen finger bones.</summary>
    public class HandRig
    {
        // Where the bones sit inside MageHand.partmesh, a right hand with its back up. Tools/ModelGenerator/mage.c has the same numbers.
        static readonly Vector3[] Base = { new Vector3(-0.0270f, 0.0035f, 0.0880f), new Vector3(-0.0088f, 0.0055f, 0.0930f), new Vector3(0.0092f, 0.0045f, 0.0900f), new Vector3(0.0255f, 0.0005f, 0.0820f), new Vector3(-0.0215f, -0.0090f, 0.0215f) };
        static readonly Vector3[] Way = { new Vector3(-0.085f, 0f, 1f), new Vector3(-0.015f, 0f, 1f), new Vector3(0.065f, 0f, 1f), new Vector3(0.165f, 0f, 1f), new Vector3(-0.60f, -0.10f, 0.79f) };
        static readonly float[] Length = { 0.0810f, 0.0905f, 0.0845f, 0.0665f, 0.0845f };
        const int Thumb = 4, Bones = 16, Ties = 4;

        public static int Smoothing = 40;
        readonly Transform root; readonly float mirror;
        readonly Mesh mesh; readonly Vector3[] restAt, restNormal, at, normal; readonly int[] bone; readonly float[] weight;
        readonly Vector3[] joint = new Vector3[Bones], moved = new Vector3[Bones]; readonly Quaternion[] frame = new Quaternion[5], spin = new Quaternion[Bones]; 
        readonly Vector3[] ex = new Vector3[Bones], ey = new Vector3[Bones], ez = new Vector3[Bones], shift = new Vector3[Bones]; // each bone's turn as three axes, plus its movement

        public Transform Root => root;
        public Vector3 Fingertip { get; private set; }
        public Vector3 PalmCentre => root.TransformPoint(0f, -0.035f, 0.065f);

        /// <param name="left">true builds the mirror image</param>
        public HandRig(string name, ArtSet art, Transform parent, bool left)
        {
            mirror = left ? -1f : 1f;
            mesh = Object.Instantiate(art.mageHand); mesh.name = name; mesh.MarkDynamic();
            restAt = mesh.vertices; restNormal = mesh.normals; at = new Vector3[restAt.Length]; normal = new Vector3[restAt.Length];
            int[] skin = mesh.triangles; if (left) { int[] t = mesh.triangles; for (int i = 0; i < t.Length; i += 3) { int swap = t[i]; t[i] = t[i + 1]; t[i + 1] = swap; } mesh.triangles = t; }
            for (int f = 0; f < 5; f++)
            {
                Vector3 way = Way[f].normalized; frame[f] = Quaternion.LookRotation(way, f == Thumb ? new Vector3(-0.42f, 0.88f, -0.21f) : Vector3.up);
                for (int j = 0; j < 3; j++) { joint[1 + f * 3 + j] = Base[f] + way * Along(f, j); }
            }
            var tie = new float[restAt.Length * Bones]; for (int i = 0; i < restAt.Length; i++) { Bind(i, tie); }
            tie = Relax(tie, skin, Smoothing); bone = new int[restAt.Length * Ties]; weight = new float[restAt.Length * Ties]; for (int i = 0; i < restAt.Length; i++) { Keep(i, tie); }
            root = Convert.Piece(name, mesh, art.prop, parent); root.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // Distance from a finger's base to each of its three joints
        static float Along(int finger, int j) { return j == 0 ? 0f : finger == Thumb ? (j == 1 ? 0.036f : 0.066f) : Length[finger] * (j == 1 ? 0.46f : 0.76f); }

        // Ties each point of skin to the nearest bone, blended with its neighbour across the joint.
        void Bind(int i, float[] tie)
        {
            Vector3 p = restAt[i]; int best = -1; float nearest = float.MaxValue, second = float.MaxValue, along = 0f;
            for (int f = 0; f < 5; f++)
            {
                Vector3 way = Way[f].normalized; float s = Vector3.Dot(p - Base[f], way); if (s < (f == Thumb ? -0.012f : -0.010f)) { continue; }
                float off = (p - (Base[f] + way * Mathf.Clamp(s, 0f, Length[f]))).magnitude; if (off < nearest) { second = nearest; nearest = off; best = f; along = s; } else if (off < second) { second = off; }
            }
            i *= Bones; if (best < 0) { tie[i] = 1f; return; }
            float reach = best == Thumb ? Mathf.Lerp(0.019f, 0.014f, along / 0.03f) : 0.0135f, hold = 1f - Mathf.SmoothStep(0f, 1f, (nearest - reach) / 0.006f); // skin far from the finger belongs to the palm
            int first = 1 + best * 3; float soft = best == Thumb ? 0.011f : 0.0075f;
            float web = Mathf.SmoothStep(0f, 1f, (second - nearest) / 0.006f), free = Mathf.SmoothStep(0f, 1f, (along - 0.010f) / 0.012f); // the skin between two fingers belongs to neither
            float k = Mathf.SmoothStep(0f, 1f, (along + soft) / (soft * 2f)) * Mathf.Lerp(hold * web, 1f, free);
            if (along < Along(best, 1) - 0.006f) { tie[i] = 1f - k; tie[i + first] = k; return; }
            int j = along < (Along(best, 1) + Along(best, 2)) * 0.5f ? 1 : 2;
            float next = Mathf.SmoothStep(0f, 1f, (along - Along(best, j) + 0.006f) / 0.012f); tie[i + first + j - 1] = 1f - next; tie[i + first + j] = next;
        }

        // Spreads the ties along the skin itself, so that no two neighbouring points are ever pulled in very different directions.
        float[] Relax(float[] tie, int[] skin, int rounds)
        {
            var same = new int[restAt.Length]; var known = new System.Collections.Generic.Dictionary<Vector3, int>(); // points that lie on top of each other move as one
            for (int i = 0; i < same.Length; i++) { if (!known.TryGetValue(restAt[i], out same[i])) { known[restAt[i]] = same[i] = i; } }
            var sum = new float[tie.Length]; var count = new float[same.Length];
            for (int round = 0; round < rounds; round++)
            {
                System.Array.Clear(sum, 0, sum.Length); System.Array.Clear(count, 0, count.Length);
                for (int t = 0; t < skin.Length; t++)
                {
                    int a = same[skin[t]], b = same[skin[t % 3 == 2 ? t - 2 : t + 1]]; count[a]++; count[b]++;
                    for (int k = 0; k < Bones; k++) { sum[a * Bones + k] += tie[b * Bones + k]; sum[b * Bones + k] += tie[a * Bones + k]; }
                }
                for (int i = 0; i < same.Length; i++)
                {
                    int a = same[i]; if (count[a] <= 0f) { continue; }
                    for (int k = 0; k < Bones; k++) { tie[i * Bones + k] = a == i ? (tie[i * Bones + k] + sum[i * Bones + k] / count[i]) * 0.5f : tie[a * Bones + k]; }
                }
            }
            return tie;
        }

        // Each point keeps its four strongest ties.
        void Keep(int i, float[] tie)
        {
            float total = 0f;
            for (int n = 0; n < Ties; n++)
            {
                int best = 0; for (int k = 1; k < Bones; k++) { if (tie[i * Bones + k] > tie[i * Bones + best]) { best = k; } }
                float w = tie[i * Bones + best]; bone[i * Ties + n] = best; weight[i * Ties + n] = w < 0.01f ? 0f : w; total += weight[i * Ties + n]; tie[i * Bones + best] = 0f;
            }
            for (int n = 0; n < Ties; n++) { weight[i * Ties + n] /= total; }
        }

        public void Set(HandPose p)
        {
            root.localPosition = p.at; root.localRotation = Quaternion.Euler(p.turn.x, p.turn.y, p.turn.z);
            Curl(0, p.index, -3f); Curl(1, p.middle, -1f); Curl(2, p.ring, 1.5f); Curl(3, p.little, 4f); Curl(Thumb, p.thumb, 0f);
            Skin();
        }

        // Bends one finger. A relaxed hand is never quite straight, and a closing fist draws the fingers together.
        void Curl(int f, float amount, float spread)
        {
            bool thumb = f == Thumb; int b = 1 + f * 3; Quaternion rest = frame[f], back = Quaternion.Inverse(rest);
            Quaternion one = thumb ? Quaternion.Euler(-4f + 26f * amount, -6f + 34f * amount, 0f) : Quaternion.Euler(5f + 66f * amount, spread * (1f - amount * 1.6f), 0f);
            Quaternion two = Quaternion.Euler(thumb ? 4f + 34f * amount : 9f + 88f * amount, 0f, 0f), three = Quaternion.Euler(thumb ? 2f + 46f * amount : 6f + 48f * amount, 0f, 0f);
            spin[b] = rest * one * back; spin[b + 1] = rest * one * two * back; spin[b + 2] = rest * one * two * three * back;
            moved[b] = joint[b]; moved[b + 1] = moved[b] + spin[b] * (joint[b + 1] - joint[b]); moved[b + 2] = moved[b + 1] + spin[b + 1] * (joint[b + 2] - joint[b + 1]);
        }

        void Skin()
        {
            spin[0] = Quaternion.identity;
            for (int b = 0; b < Bones; b++) { ex[b] = spin[b] * Vector3.right; ey[b] = spin[b] * Vector3.up; ez[b] = spin[b] * Vector3.forward; shift[b] = moved[b] - spin[b] * joint[b]; }
            for (int i = 0, t = 0; i < at.Length; i++, t += Ties)
            {
                Vector3 p = restAt[i], n = restNormal[i], q = default, m = default;
                for (int k = 0; k < Ties; k++)
                {
                    float w = weight[t + k]; if (w <= 0f) { break; }
                    int b = bone[t + k]; Vector3 x = ex[b], y = ey[b], z = ez[b], d = shift[b];
                    q.x += w * (x.x * p.x + y.x * p.y + z.x * p.z + d.x); q.y += w * (x.y * p.x + y.y * p.y + z.y * p.z + d.y); q.z += w * (x.z * p.x + y.z * p.y + z.z * p.z + d.z);
                    m.x += w * (x.x * n.x + y.x * n.y + z.x * n.z); m.y += w * (x.y * n.x + y.y * n.y + z.y * n.z); m.z += w * (x.z * n.x + y.z * n.y + z.z * n.z);
                }
                q.x *= mirror; m.x *= mirror; at[i] = q; normal[i] = m;
            }
            mesh.vertices = at; mesh.normals = normal; mesh.RecalculateBounds();
            Vector3 tip = moved[3] + spin[3] * (Way[0].normalized * (Length[0] * 0.24f)); tip.x *= mirror; Fingertip = root.TransformPoint(tip);
        }
    }
}
