using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// The music: Audio/Resources/Music/practice and battle. Practice picks up where it left off, battle starts from the top with every match, and one fades into the other.
    /// Both files are cut to whole bars, so they loop in time.
    /// </summary>
    public class Soundtrack : MonoBehaviour
    {
        const float FadeIn = 1.2f, FadeOut = 0.6f; // seconds

        class Track
        {
            readonly AudioSource player; float level; bool started, fromTheTop;

            public Track(GameObject on, string file)
            {
                player = on.AddComponent<AudioSource>(); player.clip = Resources.Load<AudioClip>("Music/" + file);
                player.loop = true; player.playOnAwake = false; player.spatialBlend = 0f; player.volume = 0f; player.priority = 0; // never dropped to make room for a sound effect
                if (player.clip != null) { player.clip.LoadAudioData(); }
            }

            public void Restart() { fromTheTop = true; }

            public void Tick(bool wanted, float volume, float hush, float dt)
            {
                if (player.clip == null || player.clip.loadState != AudioDataLoadState.Loaded) { return; }
                if (fromTheTop && (level <= 0f || !player.isPlaying)) { player.Stop(); fromTheTop = started = false; level = wanted ? 1f : 0f; } // its own first beat needs no fade
                wanted = wanted && volume > 0f && !fromTheTop; level = Mathf.MoveTowards(level, wanted ? 1f : 0f, dt / (wanted ? FadeIn : FadeOut)); player.volume = Mathf.Clamp01(volume) * level * level * hush;
                if (wanted && !player.isPlaying) { if (started) { player.UnPause(); } else { player.Play(); started = true; } }
                else if (!wanted && level <= 0f && player.isPlaying) { player.Pause(); }
            }
        }

        Track practice, battle; int match = -1;

        public void Build() { practice = new Track(gameObject, "practice"); battle = new Track(gameObject, "battle"); }

        /// <param name="number">which match this is, so the battle track knows when a new one starts. 0 = practising</param>
        /// <param name="hush">1 = as loud as it is set, 0 = silent: it holds its breath in a standoff</param>
        public void Tick(int number, float practiceVolume, float battleVolume, float hush, float dt)
        {
            if (practice == null) { return; }
            if (number > 0 && number != match) { match = number; battle.Restart(); }
            practice.Tick(number == 0, practiceVolume, hush, dt); battle.Tick(number > 0, battleVolume, hush, dt);
        }
    }
}
