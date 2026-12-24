using SwordAndSpirit.Core;
using SwordAndSpirit.Presentation;
using UnityEngine;

namespace SwordAndSpirit.Game
{
    /// <summary>Runs one frame of the fight: read the controls, step the simulation, then show what happened.</summary>
    public class DuelController : MonoBehaviour
    {
        [SerializeField] ArtSet art;
        [SerializeField] Camera view;
        [SerializeField] SwordAudio sound;

        public Sim Sim { get; private set; }
        public Camera View => view;
        public string FeelNote => feel.Note;

        FeelTuning feel;
        FighterView fighter; ArenaView arena; SlashTrail slash; HitEffects effects; MageView mage; SpellView spells;

        void Awake()
        {
            // Keep the delay between button and screen as short as Unity allows.
            QualitySettings.vSyncCount = 1;
            QualitySettings.maxQueuedFrames = 1;
            Restart();
        }

        void Restart()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) { Destroy(transform.GetChild(i).gameObject); }
            Sim = new Sim();
            feel = new FeelTuning(Sim);
            feel.Reload();
            Sim.Start();

            arena = Add<ArenaView>("Arena"); arena.Build(Sim, art);
            fighter = Add<FighterView>("Fighter"); fighter.Build(art);
            slash = Add<SlashTrail>("Slash trail"); slash.Build(art);
            effects = Add<HitEffects>("Effects"); effects.Build(art);
            spells = Add<SpellView>("Spells"); spells.Build(art);
            mage = Add<MageView>("Mage"); mage.Build(art);
            sound.Build();
            PlayerControls.CaptureMouse(true);
        }

        T Add<T>(string label) where T : Component
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            return child.AddComponent<T>();
        }

        void Update()
        {
            if (Sim == null || mage == null) { Restart(); } // scripts were recompiled while playing
            float dt = Time.unscaledDeltaTime;
            feel.Tick(dt);
            Sim.Frame(PlayerControls.Read(Sim, dt), dt);

            int events = Sim.TakeEvents();
            sound.React(Sim, events);
            effects.React(Sim, events);

            Transform eye = view.transform;
            eye.SetPositionAndRotation(new Vector3(Sim.eyeX, Sim.eyeY, Sim.eyeZ), Quaternion.Euler(Sim.lookPitch, Sim.lookYaw, Sim.eyeRoll));
            view.fieldOfView = Sim.fov;
            fighter.Draw(Sim, dt);
            arena.Draw(Sim, eye.position);
            slash.Draw(Sim, eye.position, dt);
            effects.Draw(Sim, eye, dt);
            spells.Draw(Sim, eye, dt);
            mage.Draw(Sim, eye, dt);
        }
    }
}
