using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Shakes the controller. The heavy motor is for weight, the light one for steel. rumble in feel.txt sets how strong; 0 is off.</summary>
    class PadRumble
    {
        readonly PlayerControls hands; float low, high, lowFade, highFade, beat; bool running;

        public PadRumble(PlayerControls hands) { this.hands = hands; }

        void Add(float heavy, float light, float seconds) { if (heavy > low) { low = heavy; lowFade = heavy / seconds; } if (light > high) { high = light; highFade = light / seconds; } }

        /// <summary>What just happened to the player's swordsman or mage. Call before the notes are cleared.</summary>
        /// <param name="mage">true if this person is only her, false if only him. null = whoever of the two is played</param>
        public void React(Sim sim, int events, bool? mage)
        {
            const int Hers = Sim.EV_MAGEHIT | Sim.EV_FALL | Sim.EV_WARDHIT | Sim.EV_REFLECT | Sim.EV_WARD | Sim.EV_CAST | Sim.EV_BLAST | Sim.EV_RISE | Sim.EV_SPIRIT; if (mage != null) { events &= mage.Value ? Hers : ~Hers; }
            bool Is(int what) => (events & what) != 0;
            if (Is(Sim.EV_HIT)) { Add(0.25f, 0.45f, 0.12f); } if (Is(Sim.EV_BIGHIT)) { Add(0.70f, 0.70f, 0.22f); } if (Is(Sim.EV_BLOCK)) { Add(0.30f, 0.75f, 0.14f); } if (Is(Sim.EV_PARRY)) { Add(0.55f, 1f, 0.24f); } if (Is(Sim.EV_BREAK)) { Add(0.90f, 0.90f, 0.35f); }
            if (Is(Sim.EV_HURT)) { Add(sim.hurtHeavy ? 1f : 0.65f, 0.50f, sim.hurtHeavy ? 0.40f : 0.20f); } if (Is(Sim.EV_MAGEHIT)) { Add(0.70f, 0.50f, 0.25f); } if (Is(Sim.EV_SLAM)) { Add(0.40f + 0.60f * sim.slam, 0.30f, 0.30f); } if (Is(Sim.EV_LAUNCH)) { Add(0.55f, 0.40f, 0.25f); } if (Is(Sim.EV_KO)) { Add(1f, 0.60f, 0.60f); }
            if (mage == true) { return; }
            for (int i = 0; i < sim.noteCount; i++)
            {
                BowNote n = sim.notes[i];
                if (n.kind == Sim.NOTE_ONTIME) { Add(0f, 0.30f, 0.07f); } if (n.kind == Sim.NOTE_DEADLY && n.perfect) { Add(0.80f, 0.30f, 0.30f); beat = 0.18f; } if (n.kind == Sim.NOTE_SLIP) { Add(0.10f, 0.55f, 0.18f); }
                if (n.kind == Sim.NOTE_STAB) { Add(1f, 0.80f, 0.40f); } if (n.kind == Sim.NOTE_SLICE) { Add(0.50f, 1f, 0.30f); } if (n.kind == Sim.NOTE_GLINT) { Add(0f, 0.25f, 0.15f); } if (n.kind == Sim.NOTE_LOOSE) { Add(0.10f, 0.25f + 0.45f * n.power, 0.12f); } if (n.kind == Sim.NOTE_THROW) { Add(0.60f, 0.60f, 0.25f); }
            }
            if (sim.doomer == null) { return; } beat -= Time.unscaledDeltaTime; if (beat <= 0f) { beat = 0.36f; Add(0.45f, 0f, 0.12f); } // your own heart
        }

        public void Tick(float dt, float strength)
        {
            low = Mathf.Max(0f, low - lowFade * dt); high = Mathf.Max(0f, high - highFade * dt); Gamepad pad = hands.Pad; bool on = pad != null && pad.added && hands.UsingPad && strength > 0f && (low > 0.01f || high > 0.01f);
            if (on) { pad.SetMotorSpeeds(Mathf.Clamp01(low * strength), Mathf.Clamp01(high * strength)); running = true; } else if (running) { Stop(); }
        }

        public void Stop() { low = high = 0f; running = false; Gamepad pad = hands.Pad; if (pad != null && pad.added) { pad.ResetHaptics(); } }
    }
}
