using SwordAndSpirit.Core;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>Plays the fight's sounds. The swing is a recording; the rest are generated until real ones exist.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class SwordAudio : MonoBehaviour
    {
        const int Rate = 44100, Kinds = 21, Variations = 3;
        const int Swing = 0, HeavySwing = 1, Hit = 2, BigHit = 3, Parry = 4, Block = 5, Dash = 6, Step = 7, Hurt = 8;
        const int Charge = 9, Launch = 10, Slam = 11, Cast = 12, Blast = 13, Rise = 14, Summon = 15;
        const int Crack = 16, Raise = 17, Ring = 18, Pop = 19, Menace = 20;

        [SerializeField] AudioClip swing;

        AudioSource voice, hum;
        AudioClip[,] sounds;

        public void Build()
        {
            voice = GetComponent<AudioSource>();
            voice.spatialBlend = 0f; voice.playOnAwake = false;
            if (hum == null) { hum = gameObject.AddComponent<AudioSource>(); hum.spatialBlend = 0f; hum.playOnAwake = false; }
            sounds = new AudioClip[Kinds, Variations];
            for (int kind = 0; kind < Kinds; kind++) { for (int v = 0; v < Variations; v++) { sounds[kind, v] = Generate(kind, v); } }
            if (swing != null) { UseRecordedSwing(); }
        }

        static AudioClip Generate(int kind, int variation)
        {
            var data = new float[(int)(Sim.SoundLength(kind) * Rate)];
            float low = 0f; uint seed = (uint)(kind * 31 + variation * 977 + 1);
            for (int i = 0; i < data.Length; i++)
            {
                seed = unchecked(seed * 1103515245u + 12345u);
                float noise = ((seed >> 16) & 0x7fff) / 16383.5f - 1f;
                low += (noise - low) * 0.12f;
                data[i] = Mathf.Clamp(Sim.SoundSample(kind, i / (float)Rate, noise, low), -1f, 1f);
            }
            return Clip("Generated " + kind + "." + variation, data, Rate);
        }

        // Tiny pitch changes stop repeats sounding robotic. The overhead plays deeper.
        void UseRecordedSwing()
        {
            var raw = new float[swing.samples * swing.channels];
            if (!swing.GetData(raw, 0)) { return; }
            var wave = new float[swing.samples];
            for (int i = 0; i < wave.Length; i++) { wave[i] = raw[i * swing.channels]; }
            for (int v = 0; v < Variations; v++)
            {
                float pitch = 0.97f + 0.03f * v;
                sounds[Swing, v] = Clip("Swing " + v, Repitch(wave, pitch), swing.frequency);
                sounds[HeavySwing, v] = Clip("Heavy swing " + v, Repitch(wave, pitch * 0.83f), swing.frequency);
            }
        }

        static float[] Repitch(float[] wave, float pitch)
        {
            var data = new float[(int)((wave.Length - 1) / pitch)];
            for (int i = 0; i < data.Length; i++) { float at = i * pitch; int k = (int)at; data[i] = Mathf.Lerp(wave[k], wave[Mathf.Min(k + 1, wave.Length - 1)], at - k); }
            return data;
        }

        static AudioClip Clip(string label, float[] data, int rate)
        {
            AudioClip clip = AudioClip.Create(label, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <param name="mine">false for the other team, which is a little quieter</param>
        public void React(Sim sim, int events, bool mine)
        {
            if (sounds == null) { Build(); }
            loud = mine ? 1f : 0.7f;
            if ((events & Sim.EV_SWING) != 0) { Play(Swing, sim.swing_volume); }
            if ((events & Sim.EV_HEAVY) != 0) { Play(HeavySwing, sim.swing_volume); }
            if ((events & Sim.EV_HIT) != 0) { Play(Hit); }
            if ((events & Sim.EV_BIGHIT) != 0) { Play(BigHit); }
            if ((events & Sim.EV_PARRY) != 0) { Play(Parry); }
            if ((events & Sim.EV_BLOCK) != 0) { Play(Block); }
            if ((events & Sim.EV_DASH) != 0) { Play(Dash); }
            if ((events & (Sim.EV_JUMP | Sim.EV_LAND)) != 0) { Play(Step); }
            else if ((events & Sim.EV_STEP) != 0) { Play(Step, sim.step_volume); }
            if ((events & Sim.EV_LAUNCH) != 0) { Play(Launch, 0.9f); }
            if ((events & Sim.EV_SLAM) != 0) { Play(Slam, 0.5f + 0.5f * sim.slam); }
            if ((events & Sim.EV_CAST) != 0) { Play(Cast, 0.6f); }
            if ((events & Sim.EV_BLAST) != 0) { Play(Blast, 0.75f); }
            if ((events & Sim.EV_RISE) != 0) { Play(Rise, 0.8f); }
            if ((events & Sim.EV_SPIRIT) != 0) { Play(Summon, 0.6f); }
            if ((events & Sim.EV_BONK) != 0) { Play(Step, 0.7f); }
            if ((events & Sim.EV_CUTSTONE) != 0) { Play(Crack, 0.9f); }
            if ((events & Sim.EV_FOE) != 0) { Play(Menace, 0.45f); }
            if ((events & Sim.EV_FOEHIT) != 0) { Play(Hit); }
            if ((events & Sim.EV_FOEDOWN) != 0) { Play(Pop, 0.8f); }
            if ((events & Sim.EV_WARD) != 0) { Play(Raise, 0.5f); }
            if ((events & Sim.EV_WARDHIT) != 0) { Play(Ring, 0.7f); }
            if ((events & Sim.EV_REFLECT) != 0) { Play(Parry); }
            if ((events & Sim.EV_MAGEHIT) != 0) { Play(Hurt); }
            if ((events & Sim.EV_FALL) != 0) { Play(Launch, 0.6f); }
            if ((events & Sim.EV_PAGE) != 0) { Play(Swing, 0.25f); }
            if ((events & Sim.EV_SWAP) != 0) { Play(Dash, 0.5f); }
            if ((events & Sim.EV_KO) != 0) { Play(Slam, 1f); Play(BigHit, 1f); }
            if (mine && sim.charging && !hum.isPlaying && sim.charge < 0.9f) { hum.clip = sounds[Charge, 0]; hum.volume = 0.5f; hum.Play(); }
            if (mine && !sim.charging && hum.isPlaying) { hum.Stop(); }
            if ((events & (Sim.EV_HURT | Sim.EV_BREAK)) != 0) { Play(Hurt); }
        }

        float loud = 1f;
        void Play(int kind, float volume = 0.8f) { voice.PlayOneShot(sounds[kind, Random.Range(0, Variations)], volume * loud); }
    }
}
