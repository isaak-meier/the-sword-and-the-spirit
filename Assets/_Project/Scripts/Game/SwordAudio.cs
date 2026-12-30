using System.Collections.Generic;
using SwordAndSpirit.Core;
using SwordAndSpirit.Presentation;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// Plays the fight's sounds. They are ordinary files in Audio/Resources/Sounds, named by what they are for: hit_1, hit_2, block_1...
    /// To change one, replace the file or add another number. Nothing here needs editing.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SwordAudio : MonoBehaviour
    {
        class Voice { public AudioSource source; public float volume; public bool big; }

        [SerializeField] AudioClip swing;

        readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>(); readonly Dictionary<string, int> last = new Dictionary<string, int>();
        readonly List<Voice> voices = new List<Voice>(); AudioSource hum, wind; Transform ear; readonly List<Transform> ears = new List<Transform>(); float duck, beatT, loud = 0.8f, gust, blowing; int phase = -1; readonly bool[] rebounding = new bool[2]; Sim charging;

        public void Build(Transform listener)
        {
            ear = listener; Hear(new[] { listener }); if (hum != null) { return; }
            hum = GetComponent<AudioSource>(); hum.spatialBlend = 0f; hum.playOnAwake = false;
            wind = gameObject.AddComponent<AudioSource>(); wind.spatialBlend = 0f; wind.playOnAwake = false; wind.volume = 0f;
            for (int i = 0; i < 20; i++) { AudioSource source = gameObject.AddComponent<AudioSource>(); source.spatialBlend = 0f; source.playOnAwake = false; voices.Add(new Voice { source = source }); }
            var found = new SortedDictionary<string, List<AudioClip>>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sounds"))
            {
                int cut = clip.name.LastIndexOf('_'); string kind = cut > 0 && int.TryParse(clip.name.Substring(cut + 1), out _) ? clip.name.Substring(0, cut) : clip.name;
                if (!found.TryGetValue(kind, out List<AudioClip> list)) { found[kind] = list = new List<AudioClip>(); } list.Add(clip);
            }
            foreach (KeyValuePair<string, List<AudioClip>> pair in found) { clips[pair.Key] = pair.Value.ToArray(); }
            if (swing != null) { clips["swing"] = new[] { swing }; }
        }

        /// <summary>Everybody who listens. With several, a sound is as loud as it is for the nearest one, and comes from the middle.</summary>
        public void Hear(IEnumerable<Transform> all) { ears.Clear(); ears.AddRange(all); }

        /// <summary>Once a frame, after everything has been played.</summary>
        public void Tick()
        {
            Mix(); if (wind.clip == null && clips.TryGetValue("wind", out AudioClip[] air)) { wind.clip = air[0]; wind.loop = true; } float want = 0.55f * loud * gust * gust; gust = 0f; blowing = Mathf.Lerp(blowing, want, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime)); wind.volume = blowing; wind.pitch = 0.75f + 0.7f * Mathf.Sqrt(blowing / Mathf.Max(0.01f, 0.55f * loud));
            if (blowing > 0.004f && !wind.isPlaying && wind.clip != null) { wind.Play(); } else if (blowing <= 0.004f && wind.isPlaying) { wind.Stop(); }
        }

        // Wind in the ears of a mage somebody plays
        void Wind(Sim sim) { if (sim.Played() && sim.Flies() && !sim.Inside() && sim.downT <= 0f) { gust = Mathf.Max(gust, Mathf.Clamp01((Mathf.Sqrt(sim.mageVX * sim.mageVX + sim.mageVY * sim.mageVY + sim.mageVZ * sim.mageVZ) - 5f) / 14f)); } }

        /// <param name="mine">false for the other team, which is a little quieter</param>
        public void React(Sim sim, int events, bool mine)
        {
            if (mine) { loud = Mathf.Max(0f, sim.sound_volume); }
            Vector3 body = new Vector3(sim.x, sim.y + 1f, sim.z), mage = new Vector3(sim.mageX, sim.mageY, sim.mageZ), hit = sim.hitSpot.ToWorld(), foe = sim.foeSpot.ToWorld(); float team = mine ? 1f : 0.75f;
            bool Is(int what) => (events & what) != 0;

            // Swords
            bool spear = sim.weapon == Sim.SPEAR; if (spear && Is(Sim.EV_SWING)) { Play("spear_jab", body, sim.swing_volume * team); } else if (spear && Is(Sim.EV_HEAVY)) { Play(sim.cut == Sim.OVERHEAD ? "spear_sweep" : "spear_jab", body, 1.1f * sim.swing_volume * team, sim.cut == Sim.OVERHEAD ? 1f : 0.80f); }
            else if (Is(Sim.EV_SWING)) { Play("swing", body, sim.swing_volume * team); }
            else if (Is(Sim.EV_HEAVY)) { Play("swing", body, sim.swing_volume * team, 0.83f); }
            if (Is(Sim.EV_HIT)) { Play("hit", hit, 0.9f); }
            if (Is(Sim.EV_BIGHIT)) { Play("hit_heavy", hit, 1f, 1f, true); }
            if (Is(Sim.EV_PARRY)) { Play("parry", body, 1f, 1f, true); }
            if (Is(Sim.EV_BLOCK) && !Is(Sim.EV_BREAK)) { Play("block", body, sim.stopHeavy ? 1f : 0.85f, sim.stopHeavy ? 0.92f : 1f, true); }
            if (Is(Sim.EV_BREAK)) { Play("guard_break", body, 1f, 1f, true); }
            if (mine) { bool now = sim.state == Sim.REBOUND; int side = sim.stoneBase == 0 ? 0 : 1; if (now && !rebounding[side]) { Play("rebound", body, 0.8f); } rebounding[side] = now; } // your own sword jumping in your hands
            if (Is(Sim.EV_HURT) && mine) { Play("hurt", body, 0.9f); }
            if (Is(Sim.EV_KO)) { bool cut = sim.fallen && sim.slain != Sim.WHOLE; Play("knockout", body, cut ? 0.55f : 1f, cut ? 0.85f : 1f, !cut); }

            // Moving
            if (Is(Sim.EV_DASH)) { Play("dash", body, 0.8f * team); }
            if (Is(Sim.EV_LAND)) { Play("land", body, 0.8f * team); }
            else if (Is(Sim.EV_JUMP)) { Play("step", body, 0.8f * team); }
            else if (Is(Sim.EV_STEP)) { Play("step", body, sim.step_volume * 1.6f * team); }
            if (Is(Sim.EV_LAUNCH)) { Play("launch", body, 0.9f * team); }
            if (Is(Sim.EV_SLAM)) { Play("slam", body, 0.5f + 0.5f * sim.slam, 1f, true); }

            // Magic
            if (Is(Sim.EV_CAST)) { Play(sim.castKind == Sim.STAR ? "star_cast" : "cast", mage, 0.9f * team); }
            if (Is(Sim.EV_STARHIT)) { Play("star_hit", sim.blast.ToWorld(), 1f, 1f, true); } else if (Is(Sim.EV_BLAST)) { Play("star_miss", sim.blast.ToWorld(), 0.8f * team); }
            if (Is(Sim.EV_RISE)) { Play("stone_rise", sim.rise.ToWorld(), 0.85f); }
            if (Is(Sim.EV_CUTSTONE)) { Play("stone_cut", hit, 0.9f); }
            if (Is(Sim.EV_SPIRIT)) { Play("summon", sim.bonk.ToWorld(), 0.8f * team); }
            if (Is(Sim.EV_BONK)) { Play("bite", sim.bonk.ToWorld(), 0.8f); }
            if (Is(Sim.EV_FOE)) { Play("menace", foe, 0.8f); }
            if (Is(Sim.EV_FOEHIT)) { Play("bite", foe, 0.9f); }
            if (Is(Sim.EV_FOEDOWN)) { Play("pop", foe, 0.9f); }
            if (Is(Sim.EV_WARD)) { Play("shield_up", mage, 0.8f * team); }
            if (Is(Sim.EV_WARDHIT)) { Play("shield_hit", mage, 0.95f * team); }
            if (Is(Sim.EV_REFLECT)) { Play("parry", mage, 0.9f * team, 1.1f); }
            if (Is(Sim.EV_MAGEHIT)) { Play(mine ? "hurt" : "hit", mage, 0.9f, 1.15f); }
            if (Is(Sim.EV_FALL)) { Play("launch", mage, 0.5f * team, 0.8f); }
            if (Is(Sim.EV_PAGE) && mine) { Play("page", mage, 0.9f); }
            if (Is(Sim.EV_SWAP) && mine) { Play("swap", ear.position, 0.9f); }
            if (!mine) { return; }

            if (sim.Fighting() && sim.phase != phase && sim.phase != Sim.OVER) { Play(sim.phase == Sim.READY ? "round" : "fight", ear.position, 0.8f); }
            phase = sim.Fighting() ? sim.phase : -1;
            if (sim.charging && !hum.isPlaying && sim.charge < 0.9f && (charging = sim) != null && clips.TryGetValue("charge", out AudioClip[] rising)) { hum.clip = rising[0]; hum.Play(); } hum.volume = 0.7f * loud;
            if (charging == sim && !sim.charging && hum.isPlaying) { hum.Stop(); }
            if (sim.doomer != null) { beatT -= Time.unscaledDeltaTime; if (beatT <= 0f) { beatT = 0.36f; Play("heartbeat", ear.position, 0.9f, 1f, false, true); } } // your own heart, while it lasts
        }

        /// <summary>Everything a bow did this frame.</summary>
        public void Archery(Sim sim, bool mine)
        {
            float team = mine ? 1f : 0.75f; Wind(sim);
            for (int i = 0; i < sim.noteCount; i++)
            {
                BowNote n = sim.notes[i]; Vector3 at = n.at.ToWorld(); float k = n.power;
                if (n.kind == Sim.NOTE_DRAW) { Play("bow_draw", at, 0.8f * team); }
                if (n.kind == Sim.NOTE_READY && mine) { Play("bow_ready", at, 0.8f); }
                if (n.kind == Sim.NOTE_LOOSE) { Play("bow_loose", at, (0.55f + 0.45f * k) * team, 1.12f - 0.18f * k); if (n.perfect) { Play("bow_perfect", at, 0.9f * team, 1f, true); } }
                if (n.kind == Sim.NOTE_HIT) { Play("arrow_hit", at, 0.75f + 0.25f * k, 1.08f - 0.12f * k); if (n.perfect) { Play("hit_heavy", at, 0.9f, 1.1f, true); } }
                if (n.kind == Sim.NOTE_THROW) { Play("spear_throw", at, team, 1f, true); }
                if (n.kind == Sim.NOTE_PIERCE) { Play("hit_heavy", at, 1f, 0.94f, true); }
                if (n.kind == Sim.NOTE_SPUN) { Play("spear_spin", at, 0.9f * team); }
                if (n.kind == Sim.NOTE_RETURN && mine) { Play("spear_back", at, 0.9f); }
                if (n.kind == Sim.NOTE_CARD && mine) { Play("on_time", at, 0.45f, 1f + 0.5f * k, false, true); }
                if (n.kind == Sim.NOTE_CHAIN && mine) { Play("on_time", at, 0.65f, Mathf.Pow(1.122f, Mathf.Min(k, 12f) - 1f) * 0.8f, false, true); } // a step higher with every card
                if (n.kind == Sim.NOTE_UNCHAIN && mine) { Play("dropped", at, 0.6f, k > 0.5f ? 0.8f : 1.3f, false, true); }
                if (n.kind == Sim.NOTE_DRY && mine) { Play("dropped", at, 0.8f, 0.8f, false, true); }
                if (n.kind == Sim.NOTE_MANA) { Play("glint", at, mine ? 0.8f : 0.4f, 1.1f + 0.3f * k, false, mine); }
                if (n.kind == Sim.NOTE_LANCE) { Play("bow_perfect", at, 0.9f * team, 1.1f, true); }
                if (n.kind == Sim.NOTE_QUAKE) { Play(k > 0.5f ? "slam" : "stone_rise", at, k > 0.5f ? 1f : 0.8f, 0.75f, true); }
                if (n.kind == Sim.NOTE_BLINK) { Play("slip", at, team, 0.8f, true); }
                if (n.kind == Sim.NOTE_SNARED) { Play("shield_hit", at, 1f, 0.7f, true); Play("menace", at, 1f, 0.7f); }
                if (n.kind == Sim.NOTE_MARK && mine) { Play("shield_up", at, 0.7f, 1.3f); }
                if (n.kind == Sim.NOTE_TRAP && mine) { Play("menace", at, 0.8f, 1.3f); }
                if (n.kind == Sim.NOTE_ORDER && mine) { Play("feint", at, 0.8f, 1.2f, false, true); }
                if (n.kind == Sim.NOTE_BOLT) { Play("bow_loose", at, 0.5f, 1.25f); }
                if (n.kind == Sim.NOTE_STICK) { Play("arrow_stick", at, 0.45f + 0.4f * k); }
                if (n.kind == Sim.NOTE_ONTIME && mine) { Play("on_time", at, 0.75f, Mathf.Pow(1.122f, Mathf.Min(k, 6f)) * (n.perfect ? 1.12f : 1f), false, true); } // a step higher with every cut
                if (n.kind == Sim.NOTE_DROP && mine) { Play("dropped", at, 0.8f); }
                if (n.kind == Sim.NOTE_DEADLY && (mine || sim.rival != null)) { Play("time_slows", at, n.perfect ? 1f : 0.55f, n.perfect ? 1f : 1.25f, true); if (n.perfect) { beatT = 0.18f; } }
                if (n.kind == Sim.NOTE_SLIP) { Play("slip", at, team, 1f, mine); }
                if (n.kind == Sim.NOTE_FUMBLE && mine) { Play("dropped", at, 0.7f, 1.3f); }
                if (n.kind == Sim.NOTE_GLINT) { Play("glint", at, mine ? 0.8f : 0.9f, mine ? 1f : 0.82f); }
                if (n.kind == Sim.NOTE_WINDED) { Play("winded", at, 0.9f * team); }
                if (n.kind == Sim.NOTE_FEINT && mine) { Play("feint", at, 0.7f); }
                if (n.kind == Sim.NOTE_TECH) { Play("tech", at, 0.9f * team); }
                if (n.kind == Sim.NOTE_SLICE) { Play("neck_slice", at, 1f, 1f, true); }
                if (n.kind == Sim.NOTE_STAB) { Play("heart_stab", at, 1f, 1f, true); }
                if (n.kind == Sim.NOTE_COLLAPSE) { Play("body_fall", at, 0.9f); }
                if (n.kind == Sim.NOTE_BLOCKED) { Play("block", at, 0.7f, 1.25f); }
                if (n.kind == Sim.NOTE_LAUNCH && k > 9f) { float s = Mathf.Clamp01((k - 9f) / 9f); Play("hit_heavy", at, 0.45f + 0.45f * s, 1.15f - 0.30f * s, true); if (s > 0.35f) { Play("spear_throw", at, 0.5f * s, 0.75f); } }
                if (n.kind == Sim.NOTE_BOUNCE) { Play("body_fall", at, 1f, 1.25f, true); }
                if (n.kind == Sim.NOTE_CANCEL && mine) { Play("feint", at, 0.5f, 1.35f, false, true); }
                if (n.kind == Sim.NOTE_FLAP) { Play("flap", at, mine ? 0.75f : 0.6f); }
                if (n.kind == Sim.NOTE_TOUCH) { Play("step", at, 0.6f + 0.4f * k, 0.85f); }
                if (n.kind == Sim.NOTE_PACE) { Play("step", at, 0.45f, 1.15f); }
                if (n.kind == Sim.NOTE_SIT && mine) { Play("calm", at, 0.7f, 1f, false, true); }
                if (n.kind == Sim.NOTE_SAND) { Play("stone_rise", at, 0.9f, 0.62f, true); }
                if (n.kind == Sim.NOTE_GRAB) { Play(k > 0.5f ? "slip" : "arrow_stick", at, 0.9f, k > 0.5f ? 0.75f : 0.55f, mine); }
                if (n.kind == Sim.NOTE_GUST) { if (k < 0.25f) { Play("spear_spin", at, 0.9f, 0.7f, true); } else if (k < 0.75f) { Play("shield_hit", at, 0.6f, 1.45f); } else { Play("slip", at, 1f, 0.55f, true); } }
                if (n.kind == Sim.NOTE_DIVE && mine) { Play(k < 0.5f ? "slip" : "shield_up", ear.position, 0.9f, k < 0.5f ? 0.55f : 1.25f, true); if (k < 0.5f) { Play("shield_up", ear.position, 0.7f, 0.65f); } }
                if (n.kind == Sim.NOTE_DOT && mine) { if (k < 0.1f) { Play("dropped", ear.position, 0.8f, 0.9f, false, true); } else { Play("on_time", ear.position, 0.6f + 0.4f * k, Mathf.Pow(1.122f, sim.dotNext - 1), false, true); if (n.perfect) { Play("glint", ear.position, 0.55f, Mathf.Pow(1.122f, sim.dotNext - 1), false, true); } } } // a step higher with every dot
                if (n.kind == Sim.NOTE_BRANCH && mine) { Play("stone_rise", ear.position, 0.5f, 1.4f); }
                if (n.kind == Sim.NOTE_SWITCH && mine) { Play("page", at, 1f, 0.7f); Play("step", at, 0.9f, 1.3f); }
            }
        }

        /// <summary>A column hits the ground.</summary>
        public void Crash(Vector3 at) { Play("slam", at, 1f, 0.72f, true); Play("stone_rise", at, 0.9f, 0.8f); }

        // A big hit pushes everything else down for a moment, so it always cuts through
        void Mix()
        {
            duck = Mathf.MoveTowards(duck, 0f, Time.unscaledDeltaTime / 0.40f); float level = 1f - 0.55f * duck;
            foreach (Voice voice in voices) { if (voice.source.isPlaying) { voice.source.volume = voice.volume * (voice.big ? 1f : level); } }
        }

        void Play(string kind, Vector3 at, float volume, float pitch = 1f, bool big = false, bool exact = false)
        {
            if (volume * loud <= 0f || !clips.TryGetValue(kind, out AudioClip[] takes)) { return; }
            last.TryGetValue(kind, out int before); int take = takes.Length < 2 ? 0 : (before + Random.Range(1, takes.Length)) % takes.Length; last[kind] = take; // never the same one twice in a row
            Voice voice = Free(); Vector3 away = at - ear.position; float far = away.magnitude; bool alone = ears.Count < 2; if (!alone) { foreach (Transform other in ears) { far = Mathf.Min(far, (at - other.position).magnitude); } }
            voice.volume = loud * volume / (1f + Mathf.Max(0f, far - 6f) * 0.030f); voice.big = big; if (big) { duck = 1f; }
            voice.source.clip = takes[take]; voice.source.pitch = exact ? pitch : pitch * Random.Range(0.97f, 1.03f); voice.source.panStereo = far < 1f || !alone ? 0f : Mathf.Clamp(Vector3.Dot(away / far, ear.right), -1f, 1f) * 0.55f * Mathf.Clamp01(far / 5f);
            voice.source.volume = voice.volume; voice.source.Play();
        }

        // A voice that is free, or else the one closest to finishing
        Voice Free()
        {
            Voice best = voices[0]; float most = -1f;
            foreach (Voice voice in voices) { if (!voice.source.isPlaying) { return voice; } float done = voice.source.time / voice.source.clip.length; if (done > most) { most = done; best = voice; } }
            return best;
        }
    }
}
