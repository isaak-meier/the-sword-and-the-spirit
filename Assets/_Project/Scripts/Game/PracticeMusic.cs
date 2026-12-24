using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// The soundtrack for practice mode: Audio/Resources/Music/practice. It fades out when a match starts and picks up where it left off afterwards.
    /// The file is cut to whole bars, so it loops in time.
    /// </summary>
    public class PracticeMusic : MonoBehaviour
    {
        const float FadeIn = 1.2f, FadeOut = 0.6f; // seconds

        AudioSource player; float level; bool started;

        public void Build()
        {
            player = gameObject.AddComponent<AudioSource>(); player.clip = Resources.Load<AudioClip>("Music/practice");
            player.loop = true; player.playOnAwake = false; player.spatialBlend = 0f; player.volume = 0f; player.priority = 0; // never dropped to make room for a sound effect
            if (player.clip != null) { player.clip.LoadAudioData(); }
        }

        public void Tick(bool practising, float volume, float dt)
        {
            if (player == null || player.clip == null || player.clip.loadState != AudioDataLoadState.Loaded) { return; }
            bool wanted = practising && volume > 0f; level = Mathf.MoveTowards(level, wanted ? 1f : 0f, dt / (wanted ? FadeIn : FadeOut)); player.volume = Mathf.Clamp01(volume) * level * level;
            if (wanted && !player.isPlaying) { if (started) { player.UnPause(); } else { player.Play(); started = true; } }
            else if (!wanted && level <= 0f && player.isPlaying) { player.Pause(); }
        }
    }
}
