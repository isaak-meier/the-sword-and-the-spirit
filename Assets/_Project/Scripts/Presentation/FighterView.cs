using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Puts the swordsman's models on the bones the simulation works out. It never changes the fight.</summary>
    public class FighterView : MonoBehaviour
    {
        const float TorsoLength = 0.5f; // metres the torso model was built at

        // Positions in Sim.bones, in the order Sim.BuildFigure draws them.
        const int Torso = 0, Head = 2, Blade = 11, RightUpperArm = 12, LeftUpperArm = 14, RightThigh = 16, LeftThigh = 19;

        Transform torso, head, sword;
        readonly Transform[] arms = new Transform[4], legs = new Transform[6];
        ClothRibbon scarfLong, scarfShort, sashLong, sashShort;

        public void Build(ArtSet art)
        {
            torso = Convert.Piece("Torso", art.torso, art.character, transform);
            head = Convert.Piece("Head", art.head, art.character, transform);
            sword = Convert.Piece("Sword", art.sword, art.character, transform);
            for (int side = 0; side < 2; side++)
            {
                string label = side == 0 ? "Right " : "Left ";
                arms[side * 2] = Convert.Piece(label + "upper arm", art.upperArm, art.character, transform);
                arms[side * 2 + 1] = Convert.Piece(label + "forearm", art.forearm, art.character, transform);
                legs[side * 3] = Convert.Piece(label + "thigh", art.thigh, art.character, transform);
                legs[side * 3 + 1] = Convert.Piece(label + "shin", art.shin, art.character, transform);
                legs[side * 3 + 2] = Convert.Piece(label + "boot", art.boot, art.character, transform);
            }
            scarfLong = new ClothRibbon("Scarf, long tail", art, transform, 8, 0.15f, 0.055f, 0.095f, true, 0.0f);
            scarfShort = new ClothRibbon("Scarf, short tail", art, transform, 6, 0.13f, 0.05f, 0.08f, false, 1.7f);
            sashLong = new ClothRibbon("Sash, long tail", art, transform, 5, 0.12f, 0.035f, 0.06f, false, 3.1f);
            sashShort = new ClothRibbon("Sash, short tail", art, transform, 4, 0.11f, 0.035f, 0.055f, false, 4.4f);
        }

        public void Draw(Sim sim, float dt)
        {
            Bone spine = sim.bones[Torso];
            Place(torso, spine);
            float length = (spine.b.ToUnity() - spine.a.ToUnity()).magnitude;
            torso.localScale = new Vector3(1f, 1f, length / TorsoLength);
            Place(head, sim.bones[Head]);
            for (int side = 0; side < 2; side++)
            {
                int arm = side == 0 ? RightUpperArm : LeftUpperArm, leg = side == 0 ? RightThigh : LeftThigh;
                Place(arms[side * 2], sim.bones[arm]);
                Place(arms[side * 2 + 1], sim.bones[arm + 1]);
                for (int i = 0; i < 3; i++) { Place(legs[side * 3 + i], sim.bones[leg + i]); }
            }

            Bone blade = sim.bones[Blade];
            if (sim.state == Sim.CUT && sim.cut == Sim.TO_LEFT) { blade.up = Sim.Mul(blade.up, -1f); } // lead with the cutting edge
            Place(sword, blade);

            // Cloth hangs from the torso: x = his left, y = forward, z = up
            Vector3 left = torso.right, front = torso.up;
            scarfLong.Update(torso.TransformPoint(0.03f, -0.115f, 0.545f), left, front, dt);
            scarfShort.Update(torso.TransformPoint(-0.02f, -0.115f, 0.525f), left, front, dt);
            sashLong.Update(torso.TransformPoint(0.12f, 0.055f, 0.045f), front, left, dt);
            sashShort.Update(torso.TransformPoint(0.135f, 0.02f, 0.045f), front, left, dt);
        }

        static void Place(Transform piece, Bone bone)
        {
            Vector3 from = bone.a.ToUnity(), along = bone.b.ToUnity() - from;
            if (along.sqrMagnitude < 1e-8f) { return; }
            piece.SetPositionAndRotation(from, Quaternion.LookRotation(along, bone.up.ToUnity()));
        }
    }
}
