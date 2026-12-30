using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Presentation
{
    /// <summary>Puts the swordsman's models on the bones the simulation works out. It never changes the fight.</summary>
    public class FighterView : MonoBehaviour
    {
        const float TorsoLength = 0.5f; // metres the torso model was built at

        Transform torso, head, sword; Material skin, chest, steel;
        readonly Transform[] arms = new Transform[4], fists = new Transform[2], legs = new Transform[6];
        ArtSet art; int carried; float focus; MeshFilter blade;
        ClothRibbon scarfLong, scarfShort, sashLong, sashShort;

        public void Build(ArtSet art)
        {
            this.art = art; skin = new Material(art.character); steel = new Material(art.character); chest = new Material(art.character); // his own copies, so he can flash without anyone else doing so
            torso = Convert.Piece("Torso", art.torso, chest, transform);
            head = Convert.Piece("Head", art.head, skin, transform);
            sword = Convert.Piece("Sword", art.Sword(3), steel, transform); blade = sword.GetComponent<MeshFilter>(); carried = 3;
            for (int side = 0; side < 2; side++)
            {
                string label = side == 0 ? "Right " : "Left ";
                arms[side * 2] = Convert.Piece(label + "upper arm", art.upperArm, skin, transform);
                arms[side * 2 + 1] = Convert.Piece(label + "forearm", art.forearm, skin, transform);
                fists[side] = Convert.Piece(label + "fist", art.fist, skin, transform);
                legs[side * 3] = Convert.Piece(label + "thigh", art.thigh, skin, transform);
                legs[side * 3 + 1] = Convert.Piece(label + "shin", art.shin, skin, transform);
                legs[side * 3 + 2] = Convert.Piece(label + "boot", art.boot, skin, transform);
            }
            scarfLong = new ClothRibbon("Scarf, long tail", art, transform, 8, 0.15f, 0.055f, 0.095f, true, 0.0f);
            scarfShort = new ClothRibbon("Scarf, short tail", art, transform, 6, 0.13f, 0.05f, 0.08f, false, 1.7f);
            sashLong = new ClothRibbon("Sash, long tail", art, transform, 5, 0.12f, 0.035f, 0.06f, false, 3.1f);
            sashShort = new ClothRibbon("Sash, short tail", art, transform, 4, 0.11f, 0.035f, 0.055f, false, 4.4f);
        }

        /// <summary>Hands him another sword, 1 to 5. They all swing the same.</summary>
        public void Carry(int which) { which = Mathf.Clamp(which, 1, ArtSet.SwordNames.Length); if (which == carried) { return; } carried = which; blade.sharedMesh = art.Sword(which); }

        /// <summary>For whatever he carries on his back.</summary>
        public Transform Torso => torso;

        public void Draw(Sim sim, float dt)
        {
            Flash(sim);
            Bone spine = sim.bones[Sim.B_TORSO];
            Place(torso, spine);
            float length = (spine.b.ToUnity() - spine.a.ToUnity()).magnitude;
            torso.localScale = new Vector3(1f, 1f, length / TorsoLength);
            chest.SetFloat("_Twist", sim.hipTurn * Mathf.Deg2Rad); // the waist turns with the hips, the shoulders with the arms
            Place(head, sim.bones[Sim.B_HEAD]);
            for (int side = 0; side < 2; side++)
            {
                int arm = Sim.B_ARMS + side * 2, leg = Sim.B_LEGS + side * 3;
                Place(arms[side * 2], sim.bones[arm]);
                Place(arms[side * 2 + 1], sim.bones[arm + 1]);
                Place(fists[side], sim.bones[Sim.B_FISTS + side]); fists[side].localScale = new Vector3(side == 0 ? 1f : -1f, 1f, 1f);
                for (int i = 0; i < 3; i++) { Place(legs[side * 3 + i], sim.bones[leg + i]); }
            }

            if (sim.weapon != Sim.SWORD) { sword.SetPositionAndRotation(torso.TransformPoint(0.15f, -0.17f, 0.46f), Quaternion.LookRotation(torso.TransformDirection(new Vector3(-0.42f, 0f, -0.91f)), torso.right)); } // on his back, hilt over the shoulder
            else { Place(sword, sim.bones[Sim.B_BLADE]); }

            // Cloth hangs from the torso: x = his left, y = forward, z = up
            Vector3 left = torso.right, front = torso.up;
            scarfLong.Update(torso.TransformPoint(0.03f, -0.115f, 0.545f), left, -front, dt);
            scarfShort.Update(torso.TransformPoint(-0.02f, -0.115f, 0.525f), left, -front, dt);
            sashLong.Update(torso.TransformPoint(0.12f, 0.055f, 0.045f), front, left, dt);
            sashShort.Update(torso.TransformPoint(0.135f, 0.02f, 0.045f), front, left, dt);
        }

        // White for an instant when he is hurt. The sword lights up when it meets a guard, and gold when it parries.
        void Flash(Sim sim)
        {
            if (!sim.Fighting()) { skin.SetFloat("_Glow", 0f); chest.SetFloat("_Glow", 0f); steel.SetFloat("_Glow", 0f); return; }
            float hurt = Mathf.Clamp01(1f - sim.hurtT / (sim.hurtHeavy ? 0.16f : 0.10f)); float white = hurt > 0f && sim.slain == Sim.WHOLE ? 0.35f + 0.55f * hurt : 0f; var pale = new Color(1f, 0.96f, 0.90f); skin.SetFloat("_Glow", white); skin.SetColor("_GlowColour", pale); chest.SetFloat("_Glow", white); chest.SetColor("_GlowColour", pale);
            bool wide = sim.Rebounding(); float hot = Mathf.Max(wide ? Mathf.Clamp01(1f - sim.t / 0.40f) : 0f, Mathf.Clamp01(1f - sim.stopT / 0.30f)); bool gold = wide ? sim.parried : sim.stopT < 0.3f && sim.freeze > 0.12f;
            Color shine = wide && !gold ? new Color(1f, 0.55f, 0.25f) : gold ? new Color(1f, 0.90f, 0.45f) : new Color(0.75f, 0.90f, 1f);
            bool deadly = sim.rival != null && sim.rival.doomer == sim; focus = Mathf.MoveTowards(focus, sim.focused || (sim.sharp && sim.state == Sim.CUT) ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (deadly) { hot = 0.55f; shine = new Color(1f, 0.28f, 0.22f); } else if (hot <= 0f && focus > 0f) { hot = focus * (0.45f + 0.20f * Mathf.Sin(Time.unscaledTime * 7f)); shine = new Color(0.86f, 0.96f, 1f); } // about to kill, or sharp from a standoff
            if (sim.bloody > 0f && sim.blood > 0f && !deadly) { hot = Mathf.Max(hot, 0.42f * sim.bloody); shine = new Color(0.42f, 0.03f, 0.07f); } // wet, until he flicks it clean
            steel.SetFloat("_Glow", hot); steel.SetColor("_GlowColour", shine);
        }

        static void Place(Transform piece, Bone bone)
        {
            Vector3 from = bone.a.ToUnity(), along = bone.b.ToUnity() - from;
            if (along.sqrMagnitude < 1e-8f) { return; }
            piece.SetPositionAndRotation(from, Quaternion.LookRotation(along, bone.up.ToUnity()));
        }
    }
}
