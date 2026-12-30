using System.Collections.Generic;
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

        readonly List<Player> players = new List<Player>(); readonly Audience audience = new Audience(); PlayersScreen screen;

        public Sim Sim { get; private set; }
        public string FeelNote => feel.Note.Length > 0 ? feel.Note : moves.Note;
        /// <summary>True while people pick their teams</summary>
        public bool Choosing => screen != null && screen.Open;
        public bool Posing => workshop != null && workshop.Open;
        public float PictureScale => picture.Scale;

        Sim enemy; FeelTuning feel; MoveFile moves; AnimationWorkshop workshop; readonly SteadyPicture picture = new SteadyPicture();
        Soundtrack music; int crashes; ArenaView arena; HitEffects effects; TeamView ours, theirs;

        void Awake()
        {
            QualitySettings.vSyncCount = 1;
            QualitySettings.maxQueuedFrames = 2; // 1 would react a touch sooner, but any small delay then shows as a stutter
            Restart();
        }

        void OnEnable() { InputSystem.onDeviceChange += Plugged; }
        void OnDisable() { InputSystem.onDeviceChange -= Plugged; Still(); }
        void OnApplicationFocus(bool on) { if (!on) { Still(); } }
        void Still() { foreach (Player p in players) { p.rumble.Stop(); } }
        void Say(string words) { foreach (Player p in players) { p.hud.Say(words); } }
        void OnDestroy() { picture.Restore(); }

        void Plugged(InputDevice device, InputDeviceChange change)
        {
            if (!(device is Gamepad) || players.Count == 0) { return; } string who = string.IsNullOrEmpty(device.description.product) ? "Controller" : device.description.product; bool gone = change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) { Say(who + " connected" + (Sim.couch ? "" : ". " + players[0].words.Players + " for two players")); } else if (gone) { Say(who + " disconnected"); }
            if (gone && Sim.couch && !screen.Open && players.Exists(p => p.controls.Pad == device)) { Still(); screen.Begin(Sim.split_screen > 1.5f, "A controller has gone. Plug it in again, or change places"); }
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
            music = Add<Soundtrack>("Music", transform); music.Build(); sound.Build(view.transform); screen = GetComponent<PlayersScreen>(); if (screen == null) { screen = gameObject.AddComponent<PlayersScreen>(); } screen.End();
            workshop = GetComponent<AnimationWorkshop>(); if (workshop == null) { workshop = gameObject.AddComponent<AnimationWorkshop>(); } if (workshop.Open) { workshop.End(); }
            Alone(false); PlayerControls.CaptureMouse(true);
        }

        // ---- Who is playing ----
        void Clear()
        {
            Still(); foreach (Player p in players) { if (p.index > 0) { Destroy(p.hud); Destroy(p.camera.gameObject); } } players.Clear(); audience.Clear(); foreach (Transform child in transform) { if (child.name == Extra_) { Destroy(child.gameObject); } }
        }
        const string Extra_ = "Another camera";

        void Join(int count, bool stacked, PlayerControls controls, Sim team, bool her)
        {
            int index = players.Count; Camera camera = view;
            if (index > 0) { camera = Instantiate(view.gameObject, transform).GetComponent<Camera>(); camera.name = Extra_; Destroy(camera.GetComponent<AudioListener>()); }
            var player = new Player(index, count, stacked, camera, controls, team, her) { hud = index == 0 ? GetComponent<DuelHud>() : gameObject.AddComponent<DuelHud>() }; player.hud.Belong(player); players.Add(player); audience.Add(player.viewer); player.Look();
        }

        // One person, with everything that is plugged in. Teal against the computer
        void Alone(bool mage)
        {
            Clear(); if (Sim.couch) { Sim.EndCouch(); Sim.StartMatch(enemy); } if (mage != Sim.mageMode) { Sim.SwapTo(mage); } Join(1, false, new PlayerControls(), Sim, mage); sound.Hear(new[] { view.transform }); screen.Divide(1, false);
        }

        void Together(List<PlayersScreen.Hands> people, bool stacked)
        {
            int teal = people.FindAll(h => h.seat < 2).Count, red = people.Count - teal; bool tealMage = people.Exists(h => h.seat == 1), redMage = people.Exists(h => h.seat == 3); Clear(); if (Sim.couch) { Sim.EndCouch(); } else if (Sim.Fighting()) { Sim.EndMatch(); }
            Sim.StartCouch(enemy, teal, tealMage, red, redMage); foreach (PlayersScreen.Hands h in people) { Join(people.Count, stacked, new PlayerControls(h.pad), h.seat < 2 ? Sim : enemy, h.seat % 2 == 1); }
            sound.Hear(players.ConvertAll(p => p.camera.transform)); screen.Divide(people.Count, stacked);
        }

        // The players screen is open and the fight waits
        void Choose()
        {
            int say = screen.Tick(); if (say == 0) { return; } if (say < 0) { screen.End(); return; } List<PlayersScreen.Hands> people = screen.Seated(); if (people.Count == 0) { return; }
            screen.End(); if (screen.Stacked != Sim.split_screen > 1.5f) { feel.Save("split_screen", screen.Stacked ? "2" : "1"); } PlayerControls.CaptureMouse(true); if (people.Count == 1) { Alone(people[0].seat % 2 == 1); } else { Together(people, screen.Stacked); }
        }

        // Two friends on one team trade places when both want to
        Player asks; float askedAt = -9f;
        void Trade(Player p)
        {
            Player friend = players.Find(o => o != p && o.team == p.team); if (friend == null) { return; }
            if (asks == friend && Time.unscaledTime - askedAt < 4f) { asks = null; p.her = !p.her; friend.her = !friend.her; p.hud.Ask(0f); friend.hud.Ask(0f); p.hud.Say(p.her ? "You are the mage" : "You are the swordsman"); friend.hud.Say(friend.her ? "You are the mage" : "You are the swordsman"); return; }
            asks = p; askedAt = Time.unscaledTime; friend.hud.Ask(4f); p.hud.Say("Asking your partner to trade places");
        }

        // The controls for one fighter, from whoever plays him or her. A team with one person takes both from that person: see Sim.Listen
        Controls For(Sim team, bool her, Controls[] all) { for (int i = 0; i < players.Count; i++) { if (players[i].team == team && (team.Shared() ? players[i].her == her : !her)) { return all[i]; } } return new Controls(); }

        void Fight(float dt)
        {
            if (!Sim.couch) { Sim.Frame(players[0].controls.Read(Sim, Sim.mageMode, dt), dt); return; }
            var all = new Controls[players.Count]; for (int i = 0; i < all.Length; i++) { Player p = players[i]; all[i] = p.controls.Read(p.team, p.Mage, dt); p.team.fovMore = p.MoreView(Sim.split_view); if (all[i].swap && p.team.Shared()) { Trade(p); } }
            Sim.FrameCouch(For(Sim, false, all), For(Sim, true, all), For(enemy, false, all), For(enemy, true, all), dt);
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
            if (Sim == null || theirs == null || theirs.mage == null || players.Count == 0) { Restart(); } // scripts were recompiled while playing
            float dt = Time.unscaledDeltaTime;
            feel.Tick(dt); foreach (Player p in players) { p.controls.Watch((int)Sim.lefty); } PlayerControls hands = players[0].controls;
            picture.Tick(dt, Sim.sharpness, Sim.smooth_fps > 0.5f);
            if (screen.Open) { Choose(); return; }
            if (!staged && players.Exists(p => p.controls.PlayersPressed(Sim.couch))) { Still(); screen.Begin(Sim.split_screen > 1.5f); return; }
            if (Sim.couch && AnimationWorkshop.Pressed()) { Say("The animations are for when you are alone"); } else if (AnimationWorkshop.Pressed()) { if (workshop.Open) { workshop.End(); } else { workshop.Begin(moves, feel, new Sim { stance = Sim.ATTACK }, view, Sim.weapon); } Stage(workshop.Open); }
            if (staged) { if (workshop.Open) { Pose(dt); return; } Stage(false); }
            moves.Tick(dt);
            music.Tick(Practising ? 0 : Sim.matches, Sim.music_volume, Sim.battle_volume, (1f - Mathf.Clamp01(Sim.standoff_hush) * Mathf.SmoothStep(0f, 1f, Sim.tension)) * (1f - 0.65f * Sim.doomIn) * (1f - 0.80f * Sim.killIn), dt);
            if (hands.LeftyPressed()) { feel.Save("lefty", ((hands.Lefty + 1) % 3).ToString()); hands.Watch((int)Sim.lefty); { Say(hands.Lefty == 0 ? "Right-handed: WASD" : hands.Lefty == 1 ? "Lefty: arrow keys" : "Lefty: arrow keys, mouse buttons swapped"); } }
            if (Sim.couch) { }
            else if (hands.PracticePressed()) { if (Practising) { Sim.StartMatch(enemy); } else { Train(); } }
            else if (hands.CombosPressed()) { partner = Sim.training == Sim.COMBOS ? 0 : 1; Train(); }
            else if (Practising && hands.PartnerPressed(!(Sim.mageMode && Sim.Magic()))) { partner = (partner + 1) % Partners.Length; Train(); }
            Fight(dt);

            foreach (Player p in players) { p.Look(); }
            arena.Draw(Sim, audience);
            ours.fighter.Carry((int)Sim.sword); theirs.fighter.Carry((int)Sim.enemy_sword); Show(ours, Sim, dt);
            bool fighting = Sim.Fighting(); if (theirs.root.gameObject.activeSelf != fighting) { theirs.root.gameObject.SetActive(fighting); }
            bool witch = Sim.training == 0; if (theirs.mage.gameObject.activeSelf != witch) { theirs.mage.gameObject.SetActive(witch); }
            if (fighting) { Show(theirs, enemy, dt); }
            foreach (Player p in players) { p.rumble.Tick(dt, Sim.rumble); } sound.Tick(); effects.Draw(Sim, audience, dt * Mathf.Min(1f, this.Sim.tempo * 1.6f));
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
            Still(); staged = on; effects.gameObject.SetActive(!on); ours.mage.gameObject.SetActive(!on); ours.spells.gameObject.SetActive(!on); theirs.root.gameObject.SetActive(!on && Sim.Fighting());
        }

        void Pose(float dt)
        {
            workshop.Tick(dt); audience[0].mage = false; view.cullingMask = Audience.Mask(audience[0]); arena.Draw(workshop.Figure, audience);
            ours.fighter.Carry(workshop.Carried); ours.fighter.Draw(workshop.Figure, dt); ours.bow.Draw(workshop.Figure, audience, ours.fighter.Torso, dt); ours.spear.Draw(workshop.Figure, audience, dt); ours.slash.Draw(workshop.Figure, audience, dt);
        }

        void Show(TeamView team, Sim sim, float dt)
        {
            int events = sim.TakeEvents(); bool mine = Sim.couch ? sim.humans > 0 : sim == Sim;
            sound.React(sim, events, mine); foreach (Player p in players) { if (p.team == sim) { p.rumble.React(sim, events, sim.Shared() ? p.her : (bool?)null); } p.hud.React(sim, events, p.team == sim ? 0 : 1); } sim.numberCount = 0;
            effects.React(sim, events, team.art, team.attackers);
            if (sim == Sim && sim.crashes != crashes) { crashes = sim.crashes; Vector3 from = sim.crashFrom.ToWorld(), to = sim.crashTo.ToWorld(); sound.Crash((from + to) * 0.5f); effects.Crash(from, to); }
            sound.Archery(sim, mine); effects.Archery(sim, team.art); foreach (Player p in players) { p.hud.Archery(sim, p.team == sim ? 0 : 1); } sim.noteCount = 0;
            dt *= this.Sim.tempo; // cloth and trails hang in the air while time is slow
            team.fighter.Draw(sim, dt); team.bow.Draw(sim, audience, team.fighter.Torso, dt); team.spear.Draw(sim, audience, dt); team.slash.Draw(sim, audience, dt); team.spells.Draw(sim, audience, dt); team.mage.Draw(sim, audience, dt);
        }
    }
}
