using SwordAndSpirit.Core;
using SwordAndSpirit.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>Runs one frame of the fight: read the controls, step the simulation, then show what happened.</summary>
    public class DuelController : MonoBehaviour
    {
        // Everything that draws one team
        class TeamView
        {
            public Transform root; public ArtSet art; public Color attackers;
            public FighterView fighter; public SlashTrail slash; public MageView mage; public SpellView spells; public BowView bow; public SpearView spear;
        }

        [SerializeField] ArtSet art;
        [SerializeField] Camera view;
        [SerializeField] SwordAudio sound;

        public Sim Sim { get; private set; }
        public Camera View => view;
        public string FeelNote => feel.Note.Length > 0 ? feel.Note : moves.Note;
        public bool Posing => workshop != null && workshop.Open;
        public float PictureScale => picture.Scale;

        Sim enemy; FeelTuning feel; MoveFile moves; AnimationWorkshop workshop; readonly SteadyPicture picture = new SteadyPicture();
        DuelHud hud; readonly PadRumble rumble = new PadRumble(); Soundtrack music; int crashes; ArenaView arena; HitEffects effects; TeamView ours, theirs;

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            QualitySettings.maxQueuedFrames = 2; // 1 would react a touch sooner, but any small delay then shows as a stutter
            Restart();
        }

        void OnEnable() { InputSystem.onDeviceChange += Plugged; }
        void OnDisable() { InputSystem.onDeviceChange -= Plugged; rumble.Stop(); }
        void OnApplicationFocus(bool on) { if (!on) { rumble.Stop(); } }
        void OnDestroy() { picture.Restore(); }

        void Plugged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad) || hud == null) { return; } string who = string.IsNullOrEmpty(device.description.product) ? "Controller" : device.description.product;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) { hud.Say(who + " connected"); } else if (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed) { hud.Say(who + " disconnected"); }
        }

        void Restart()
        {
            for (int i = transform.childCount - 1; i >= 0; i--) { Destroy(transform.GetChild(i).gameObject); }
            Sim = new Sim(); enemy = new Sim(); crashes = 0;
            feel = new FeelTuning(Sim, enemy);
            feel.Reload();
            moves = new MoveFile(); moves.Reload(); Sim.moves = enemy.moves = moves.Book; // both teams share one set of moves
            Sim.Start(); enemy.Start();
            Sim.StartMatch(enemy);

            ArtSet red = TeamColours.Enemy(art);
            arena = Add<ArenaView>("Arena", transform); arena.Build(Sim, art);
            effects = Add<HitEffects>("Effects", transform); effects.Build(art);
            ours = MakeTeam("Our team", art, red, false); theirs = MakeTeam("Enemy team", red, art, true);
            music = Add<Soundtrack>("Music", transform); music.Build(); sound.Build(view.transform); hud = GetComponent<DuelHud>();
            workshop = GetComponent<AnimationWorkshop>(); if (workshop == null) { workshop = gameObject.AddComponent<AnimationWorkshop>(); } if (workshop.Open) { workshop.End(); }
            PlayerControls.CaptureMouse(true);
        }

        TeamView MakeTeam(string label, ArtSet own, ArtSet other, bool isEnemy)
        {
            var team = new TeamView { root = new GameObject(label).transform, art = own, attackers = isEnemy ? art.spells[Sim.SPIRIT] : new Color(1f, 0.36f, 0.42f) };
            team.root.SetParent(transform, false);
            team.fighter = Add<FighterView>("Fighter", team.root); team.fighter.Build(own);
            team.slash = Add<SlashTrail>("Slash trail", team.root); team.slash.Build(own);
            team.spells = Add<SpellView>("Spells", team.root); team.spells.Build(Sim, own, other, isEnemy);
            team.bow = Add<BowView>("Bow", team.root); team.bow.Build(own);
            team.spear = Add<SpearView>("Spear", team.root); team.spear.Build(own);
            team.mage = Add<MageView>("Mage", team.root); team.mage.Build(own, !isEnemy);
            return team;
        }

        static T Add<T>(string label, Transform parent) where T : Component
        {
            var child = new GameObject(label);
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        void Update()
        {
            if (Sim == null || theirs == null || theirs.mage == null) { Restart(); } // scripts were recompiled while playing
            float dt = Time.unscaledDeltaTime;
            feel.Tick(dt); PlayerControls.Watch((int)Sim.lefty);
            picture.Tick(dt, Sim.sharpness, Sim.smooth_fps > 0.5f);
            if (AnimationWorkshop.Pressed()) { if (workshop.Open) { workshop.End(); } else { workshop.Begin(moves, feel, new Sim { stance = Sim.ATTACK }, view, Sim.weapon); } Stage(workshop.Open); }
            if (staged) { if (workshop.Open) { Pose(dt); return; } Stage(false); }
            moves.Tick(dt);
            music.Tick(Practising ? 0 : Sim.matches, Sim.music_volume, Sim.battle_volume, (1f - Mathf.Clamp01(Sim.standoff_hush) * Mathf.SmoothStep(0f, 1f, Sim.tension)) * (1f - 0.65f * Sim.doomIn) * (1f - 0.80f * Sim.killIn), dt);
            if (PlayerControls.LeftyPressed()) { feel.Save("lefty", ((PlayerControls.Lefty + 1) % 3).ToString()); PlayerControls.Watch((int)Sim.lefty); if (hud != null) { hud.Say(PlayerControls.Lefty == 0 ? "Right-handed: WASD" : PlayerControls.Lefty == 1 ? "Lefty: arrow keys" : "Lefty: arrow keys, mouse buttons swapped"); } }
            if (Sim.mageMode && PlayerControls.CardsPressed()) { int next = Sim.card_system < 0.5f ? 1 : Sim.card_system < 1.5f ? 2 : 0; feel.Save("card_system", next.ToString()); if (hud != null) { hud.Say(next == 1 ? "Cards: pattern" : next == 2 ? "Cards: queue" : "The old three spells"); } }
            if (PlayerControls.PracticePressed()) { if (Practising) { Sim.StartMatch(enemy); } else { Train(); } }
            else if (PlayerControls.CombosPressed()) { partner = Sim.training == Sim.COMBOS ? 0 : 1; Train(); }
            else if (Practising && PlayerControls.PartnerPressed(!(Sim.mageMode && Sim.Magic()))) { partner = (partner + 1) % Partners.Length; Train(); }
            Sim.Frame(PlayerControls.Read(Sim, dt), dt);

            Transform eye = view.transform;
            eye.SetPositionAndRotation(new Vector3(Sim.eyeX, Sim.eyeY, Sim.eyeZ), Quaternion.Euler(Sim.lookPitch, Sim.lookYaw, Sim.eyeRoll));
            view.fieldOfView = Sim.fov;
            arena.Draw(Sim, eye.position);
            ours.fighter.Carry((int)Sim.sword); theirs.fighter.Carry((int)Sim.enemy_sword); Show(ours, Sim, eye, dt);
            bool fighting = Sim.Fighting(); if (theirs.root.gameObject.activeSelf != fighting) { theirs.root.gameObject.SetActive(fighting); }
            bool witch = Sim.training == 0; if (theirs.mage.gameObject.activeSelf != witch) { theirs.mage.gameObject.SetActive(witch); }
            if (fighting) { Show(theirs, enemy, eye, dt); }
            rumble.Tick(dt, Sim.rumble); effects.Draw(Sim, eye, dt * Mathf.Min(1f, this.Sim.tempo * 1.6f));
        }

        // ---- Practice ----
        // T goes through these. C goes straight to the combo test. The last two are the sandbag.
        static readonly string[] Partners = { "stands still", "takes your combos", "guards", "swings on a beat", "finishes", "dodges and punishes", "fights", "sandbag", "sandbag that swings" };
        static readonly int[] Kinds = { Sim.STANDS, Sim.COMBOS, Sim.GUARDS, Sim.SWINGS, Sim.FINISHES, Sim.PUNISHES, Sim.FIGHTS, 0, 0 };
        int partner;
        public bool Practising => !Sim.Fighting() || Sim.training > 0;
        public string Partner => Partners[partner];

        void Train()
        {
            if (Kinds[partner] > 0) { Sim.StartTraining(enemy, Kinds[partner]); return; }
            if (Sim.Fighting()) { Sim.EndMatch(); } Sim.bagFights = partner == Partners.Length - 1;
        }

        // The workshop borrows your swordsman and hides everyone else. The fight waits, frozen, until it closes.
        bool staged;
        void Stage(bool on)
        {
            rumble.Stop(); staged = on; effects.gameObject.SetActive(!on); ours.mage.gameObject.SetActive(!on); ours.spells.gameObject.SetActive(!on); theirs.root.gameObject.SetActive(!on && Sim.Fighting());
        }

        void Pose(float dt)
        {
            workshop.Tick(dt); Transform eye = view.transform; arena.Draw(workshop.Figure, eye.position);
            ours.fighter.Carry(workshop.Carried); ours.fighter.Draw(workshop.Figure, dt); ours.bow.Draw(workshop.Figure, eye, ours.fighter.Torso, dt); ours.spear.Draw(workshop.Figure, eye, dt); ours.slash.Draw(workshop.Figure, eye.position, dt);
        }

        void Show(TeamView team, Sim sim, Transform eye, float dt)
        {
            int events = sim.TakeEvents();
            sound.React(sim, events, sim == Sim); if (sim == Sim) { rumble.React(sim, events); }
            effects.React(sim, events, team.art, team.attackers);
            if (hud != null) { hud.React(sim, events, sim == Sim ? 0 : 1); }
            if (sim == Sim && sim.crashes != crashes) { crashes = sim.crashes; Vector3 from = sim.crashFrom.ToWorld(), to = sim.crashTo.ToWorld(); sound.Crash((from + to) * 0.5f); effects.Crash(from, to); }
            sound.Archery(sim, sim == Sim); effects.Archery(sim, team.art); if (hud != null) { hud.Archery(sim, sim == Sim ? 0 : 1); } sim.noteCount = 0;
            dt *= this.Sim.tempo; // cloth and trails hang in the air while time is slow
            team.fighter.Draw(sim, dt); team.bow.Draw(sim, eye, team.fighter.Torso, dt); team.spear.Draw(sim, eye, dt); team.slash.Draw(sim, eye.position, dt); team.spells.Draw(sim, eye, dt); team.mage.Draw(sim, eye, dt);
        }
    }
}
