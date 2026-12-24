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

    /// <summary>A first-person hand built from jointed pieces, so it can point, open, grip and draw in the air.</summary>
    public class HandRig
    {
        const float Bone = 0.034f; // length the finger model was built at

        readonly Transform root, thumbBase, thumbTip;
        readonly Transform[] knuckles = new Transform[4], middles = new Transform[4], tips = new Transform[4];
        readonly float side;

        public Transform Root => root;
        public Vector3 Fingertip => tips[0].TransformPoint(0f, 0f, 0.022f);
        public Vector3 PalmCentre => root.TransformPoint(0f, -0.03f, 0.06f);

        /// <param name="side">1 = left hand, -1 = right hand: which side the thumb is on, seen from the back of the hand</param>
        public HandRig(string name, ArtSet art, Transform parent, float side)
        {
            this.side = side;
            root = new GameObject(name).transform; root.SetParent(parent, false);
            Convert.Piece("Palm", art.magePalm, art.prop, root);
            float[] size = { 1.0f, 1.08f, 1.02f, 0.82f };
            for (int i = 0; i < 4; i++)
            {
                float across = side * (0.0285f - 0.019f * i); // index finger sits next to the thumb
                knuckles[i] = Joint("Knuckle", art.mageFinger, art.prop, root, new Vector3(across, 0.003f, 0.086f - 0.004f * Mathf.Abs(i - 1.3f)), size[i], 1.22f);
                middles[i] = Joint("Middle", art.mageFinger, art.prop, knuckles[i], new Vector3(0f, 0f, Bone * 1.22f * size[i]), size[i] * 0.95f, 0.86f);
                tips[i] = Joint("Tip", art.mageFingertip, art.prop, middles[i], new Vector3(0f, 0f, Bone * 0.86f * size[i] * 0.95f), size[i] * 0.92f, 1f);
            }
            thumbBase = Joint("Thumb", art.mageFinger, art.prop, root, new Vector3(side * 0.030f, -0.006f, 0.030f), 1.22f, 1.05f);
            thumbTip = Joint("Thumb tip", art.mageFingertip, art.prop, thumbBase, new Vector3(0f, 0f, Bone * 1.05f * 1.22f), 1.15f, 1.05f);
        }

        // An empty joint with its model inside, so stretching one bone does not stretch the next.
        static Transform Joint(string name, Mesh mesh, Material material, Transform parent, Vector3 at, float size, float length)
        {
            Transform joint = new GameObject(name).transform; joint.SetParent(parent, false); joint.localPosition = at;
            Transform model = Convert.Piece(name, mesh, material, joint); model.localScale = new Vector3(size, size, size * length);
            model.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return joint;
        }

        public void Set(HandPose p)
        {
            root.localPosition = p.at; root.localRotation = Quaternion.Euler(p.turn.x, p.turn.y, p.turn.z);
            Curl(0, p.index, 5f); Curl(1, p.middle, 1f); Curl(2, p.ring, -3f); Curl(3, p.little, -8f);
            thumbBase.localRotation = Quaternion.Euler(12f + 22f * p.thumb, side * (46f - 40f * p.thumb), side * -30f);
            thumbTip.localRotation = Quaternion.Euler(6f + 38f * p.thumb, side * -10f * p.thumb, 0f);
        }

        /// <summary>Reading grip: three fingers under the book, thumb and little finger hooked over the edge onto the pages.</summary>
        public void Hold()
        {
            thumbBase.localPosition = new Vector3(side * 0.036f, -0.018f, 0.044f); thumbBase.localRotation = Quaternion.Euler(16f, side * 16f, 0f); thumbTip.localRotation = Quaternion.Euler(-14f, side * -8f, 0f);
            knuckles[3].localPosition = new Vector3(side * -0.040f, -0.020f, 0.052f); knuckles[3].localRotation = Quaternion.Euler(16f, side * -14f, 0f); middles[3].localRotation = Quaternion.Euler(-12f, 0f, 0f); tips[3].localRotation = Quaternion.Euler(-2f, 0f, 0f);
        }

        void Curl(int i, float amount, float spread)
        {
            knuckles[i].localRotation = Quaternion.Euler(72f * amount, side * spread * (1f - amount), 0f);
            middles[i].localRotation = Quaternion.Euler(6f + 92f * amount, 0f, 0f);
            tips[i].localRotation = Quaternion.Euler(4f + 58f * amount, 0f, 0f);
        }
    }
}
