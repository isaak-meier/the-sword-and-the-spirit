using System.Collections.Generic;
using SwordAndSpirit.Core;
using SwordAndSpirit.Presentation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// Press K while playing: the fight pauses and the swordsman steps out to be posed. Pick a move, scrub through it, drag his hands and the sword tip.
    /// Every change is saved to moves.txt straight away and used by the game, for both teams.
    /// </summary>
    public class AnimationWorkshop : MonoBehaviour
    {
        struct Slider { public int part; public string label; public float low, high; public Slider(int part, string label, float low, float high) { this.part = part; this.label = label; this.low = low; this.high = high; } }

        static readonly string[] Titles = { "Stand", "Walk", "Run", "Dash", "Guard", "Charge a jump", "Rising", "Coming down", "Cut 1", "Cut 2", "Cut 3", "Finish: high (E)", "Thrust (Q)", "Stand", "Shoot", "Walk", "Run", "Dash", "Charge a jump", "Rising", "Coming down",
            "Stand", "Walk", "Run", "Dash", "Spin (guard)", "Charge a jump", "Rising", "Coming down", "Jab 1", "Jab 2", "Long jab", "Sweep (E)", "Throw (Q)",
            "Finish: right (D)", "Finish: left (A)", "Finish: low (S)", "Dodge up", "Dodge back", "Dodge left", "Dodge right", "Parry", "Out of breath", "Heart stab", "Neck slice", "Going down", "Jump smash (E in the air)" };
        static readonly int[] SwordMoves = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, Sim.FINISH_RIGHT, Sim.FINISH_LEFT, Sim.FINISH_LOW, 12, Sim.DODGE_UP, Sim.DODGE_DOWN, Sim.DODGE_LEFT, Sim.DODGE_RIGHT, Sim.BEATING, Sim.WINDED, Sim.HEART_STAB, Sim.NECK_SLICE, Sim.SLAIN, Sim.JUMP_SMASH }, BowMoves = { Sim.BOW_HOLD, Sim.BOW_WALK, Sim.BOW_RUN, Sim.BOW_DASHING, Sim.BOW_CHARGING, Sim.BOW_SOARING, Sim.BOW_DIVING, Sim.BOW_AIM }, SpearMoves = { 21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 32, 33 };
        static readonly string[] Kits = { "", "Sword", "Bow", "Spear" }; static readonly int[] FirstMoves = { 0, Sim.IDLE, Sim.BOW_HOLD, Sim.SPEAR_HOLD };
        static readonly Slider[] Body =
        {
            new Slider(KeyPart.LEAN, "Bend forward", -45f, 60f), new Slider(KeyPart.TWIST, "Turn chest", -80f, 80f), new Slider(KeyPart.HIPS, "Turn hips", -60f, 60f), new Slider(KeyPart.DROP, "Bend knees", 0f, 0.45f),
        };
        static readonly Slider[] Legs =
        {
            new Slider(KeyPart.WIDE, "Stance: wider", -0.3f, 0.9f), new Slider(KeyPart.LONG, "Stance: longer", -0.9f, 0.9f), new Slider(KeyPart.FEETSIDE, "Feet: left / right", -0.4f, 0.4f), new Slider(KeyPart.FEETAHEAD, "Feet: back / forward", -0.5f, 0.5f),
            new Slider(KeyPart.TOES, "Toes in / out", -40f, 70f), new Slider(KeyPart.KNEES, "Knees in / out", -40f, 70f),
        };
        static readonly Slider[] Sword =
        {
            new Slider(KeyPart.SIDE, "Hand: left / right", -0.7f, 0.7f), new Slider(KeyPart.UP, "Hand: down / up", 0.4f, 2f), new Slider(KeyPart.AHEAD, "Hand: back / forward", -0.7f, 0.8f),
            new Slider(KeyPart.TURN, "Blade: turn", -200f, 200f), new Slider(KeyPart.PITCH, "Blade: tilt up", -90f, 200f), new Slider(KeyPart.ROLL, "Blade: spin edge", -180f, 180f), new Slider(KeyPart.ELBOWR, "Elbow in / out", -90f, 90f),
        };
        static readonly Slider[] Left =
        {
            new Slider(KeyPart.GRIP, "Holds the sword", 0f, 1f), new Slider(KeyPart.LSIDE, "Hand: left / right", -0.8f, 0.6f), new Slider(KeyPart.LUP, "Hand: down / up", 0.4f, 2f), new Slider(KeyPart.LAHEAD, "Hand: back / forward", -0.7f, 1.05f), new Slider(KeyPart.ELBOWL, "Elbow in / out", -90f, 90f),
        };
        // With the spear: the right hand steers it, the left holds the shaft further forward
        static readonly Slider[] Spear = { Sword[0], Sword[1], Sword[2], new Slider(KeyPart.TURN, "Spear: turn", -200f, 200f), new Slider(KeyPart.PITCH, "Spear: tilt up", -90f, 200f), new Slider(KeyPart.SLIDE, "Grip further forward", -0.45f, 0.9f), Sword[6] };
        static readonly Slider[] Ahead = { new Slider(KeyPart.GRIP, "Holds the spear", 0f, 1f), new Slider(KeyPart.APART, "Hands further apart", -0.45f, 0.4f), Left[1], Left[2], Left[3], Left[4] };
        // With the bow: the free hand, how the bow points, and the hand that holds it
        static readonly Slider[] Free = { Sword[0], Sword[1], Sword[2], Sword[6] };
        static readonly Slider[] Bow = { new Slider(KeyPart.TURN, "Turn", -200f, 200f), new Slider(KeyPart.PITCH, "Tilt up", -90f, 200f), new Slider(KeyPart.ROLL, "Spin", -180f, 180f) };
        static readonly Slider[] Aimed = { new Slider(KeyPart.PITCH, "Tip: back / forward", -90f, 90f), new Slider(KeyPart.ROLL, "Lean: left / right", -90f, 90f), new Slider(KeyPart.TURN, "Swing: left / right", -90f, 90f) };
        static readonly Slider[] Limbs = { new Slider(KeyPart.BEND, "Bend the limbs", -0.4f, 1f), new Slider(KeyPart.STRINGBACK, "String: further back", -0.1f, 0.5f), new Slider(KeyPart.SLIDE, "Slide in his hand", -0.4f, 0.4f) };
        static readonly Slider[] Carried_ = { new Slider(KeyPart.ONSTRING, "Hand on the string", 0f, 1f), new Slider(KeyPart.ARROW, "Arrow on the string", 0f, 1f) };
        static readonly Slider[] Holding = { Left[1], Left[2], Left[3], Left[4] };
        static readonly float[] Speeds = { 1f, 0.5f, 0.25f, 0.1f };
        static readonly Color Ink = new Color(0.05f, 0.04f, 0.11f, 0.92f), Teal = new Color(0.2f, 0.85f, 0.87f), Gold = new Color(1f, 0.82f, 0.25f), Pink = new Color(1f, 0.45f, 0.62f), Green = new Color(0.55f, 0.92f, 0.45f), Faint = new Color(1f, 1f, 1f, 0.14f);
        static readonly V Mark = Sim.Vec(0f, 0f, -7f);

        public bool Open { get; private set; }
        public Sim Figure { get; private set; }

        /// <summary>The sword to show: yours, or the enemy's while you are choosing that one.</summary>
        public int Carried => Mathf.Clamp((int)(enemySword ? Figure.enemy_sword : Figure.sword), 1, ArtSet.SwordNames.Length);
        bool enemySword; FeelTuning feel;

        MoveFile file; int move = Sim.CUTS, key; float seconds, speed = 0.25f; bool playing = true, original, dirty, stale = true;
        float yaw = 205f, pitch = 8f, distance = 4.1f; Camera view; string note = "";
        int held = -1, slider = -1; bool turning, scrubbing, sliding; float grabDepth; Vector3 grabFrom; Vector2 grabBeside; bool grabFar; // what the mouse is holding
        readonly List<V> trail = new List<V>(); readonly List<Move> undo = new List<Move>(), redo = new List<Move>();
        readonly Dictionary<int, float> grabbed = new Dictionary<int, float>();
        GUIStyle small, strong, centred, button; Texture2D disc; float wide;

        Move Current => file.Book.Find(Sim.MoveNames[move]);
        float Length => Figure.MoveSeconds(move);
        bool Timed => Sim.IsCut(move) || Sim.IsShot(move) || move == Sim.BOW_AIM || Current.loop; int Kit => move >= Sim.FINISH_RIGHT ? Sim.SWORD : move >= Sim.SPEAR_HOLD ? Sim.SPEAR : move >= Sim.BOW_HOLD ? Sim.BOW : Sim.SWORD; bool Archer => Kit == Sim.BOW;

        public static bool Pressed() => Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;

        internal void Begin(MoveFile file, FeelTuning feel, Sim tuning, Camera view, int weapon)
        {
            this.file = file; this.feel = feel; this.view = view; enemySword = false; Figure = tuning; FeelFile.Apply(Figure, feel.Text); Figure.moves = file.Book; Figure.Start();
            Open = true; stale = true; held = -1; slider = -1; turning = scrubbing = sliding = false; if (weapon != Kit) { key = 0; Select(weapon == Sim.SWORD ? Sim.CUTS : FirstMoves[weapon]); } else { Select(move); } PlayerControls.CaptureMouse(false);
        }

        public void End() { Settle(); Open = false; PlayerControls.CaptureMouse(true); }

        /// <summary>Works out the pose and the camera for this frame.</summary>
        public void Tick(float dt)
        {
            Keys();
            if (playing && Timed && held < 0 && slider < 0 && !scrubbing && !sliding) { seconds = Mathf.Repeat(seconds + dt * speed, Length + (Current.loop ? 0f : 0.35f)); }
            if (!Timed) { seconds = 0f; }
            else if (playing || scrubbing) { key = Nearest(out _); } // the panel follows along
            Figure.moves = original ? Standard : file.Book;
            float at = Mathf.Min(seconds, Length - 0.0005f);
            if (stale) { stale = false; Figure.Preview(move, Timed ? Length - 0.0005f : 0f, Mark, trail); }
            Figure.Preview(move, Mathf.Max(0f, at), Mark, null);
            Quaternion look = Quaternion.Euler(pitch, yaw, 0f); view.transform.SetPositionAndRotation(new Vector3(Mark.x, 0.74f, Mark.z) - look * Vector3.forward * distance, look); view.fieldOfView = 40f;
        }

        MoveBook standard; MoveBook Standard => standard ?? (standard = MoveBook.Standard());

        void Keys()
        {
            Keyboard k = Keyboard.current; if (k == null) { return; }
            bool command = k.leftCommandKey.isPressed || k.leftCtrlKey.isPressed;
            if (k.spaceKey.wasPressedThisFrame) { playing = !playing; }
            if (k.leftArrowKey.wasPressedThisFrame) { Select((key + Current.keys.Count - 1) % Current.keys.Count, true); }
            if (k.rightArrowKey.wasPressedThisFrame) { Select((key + 1) % Current.keys.Count, true); }
            if (command && k.zKey.wasPressedThisFrame) { if (k.leftShiftKey.isPressed) { Step(redo, undo); } else { Step(undo, redo); } }
        }

        // ---- Editing ----
        void Select(int which) { move = which; key = Mathf.Min(key, Current.keys.Count - 1); seconds = 0f; stale = true; undo.Clear(); redo.Clear(); note = ""; }
        void Select(int which, bool pause) { key = which; playing = false; seconds = Figure.MoveMoment(move, Current.keys[key][KeyPart.AT]); }

        void Remember() { undo.Add(Current.Copy()); redo.Clear(); if (undo.Count > 200) { undo.RemoveAt(0); } }
        void Changed() { dirty = true; stale = true; original = false; }
        void Settle() { if (dirty) { dirty = false; note = file.Save() ? "Saved" : file.Note; } }

        void Step(List<Move> from, List<Move> to)
        {
            if (from.Count == 0) { return; } to.Add(Current.Copy()); file.Book.Put(from[from.Count - 1]); from.RemoveAt(from.Count - 1); key = Mathf.Min(key, Current.keys.Count - 1); Changed(); Settle();
        }

        int Nearest(out float away)
        {
            List<float[]> keys = Current.keys; int nearest = 0; away = 9f;
            for (int i = 0; i < keys.Count; i++) { float d = Mathf.Abs(Figure.MoveMoment(move, keys[i][KeyPart.AT]) - Mathf.Min(seconds, Length)); if (d < away) { away = d; nearest = i; } }
            return nearest;
        }

        // The key at this moment. Between two keys, a new one is made there, in the pose the move already has.
        int KeyHere()
        {
            if (!Timed) { return 0; }
            float clock = Figure.MoveClock(move, Mathf.Min(seconds, Length)); List<float[]> keys = Current.keys; int nearest = Nearest(out float away); if (away < 0.012f) { return nearest; }
            var made = new float[KeyPart.COUNT]; for (int i = 1; i < KeyPart.COUNT; i++) { made[i] = Current.Value(i, clock); } made[KeyPart.AT] = Mathf.Round(clock * 1000f) / 1000f;
            keys.Add(made); Current.Sort(); note = "New key pose"; return keys.IndexOf(made);
        }

        void StartEdit() { Remember(); playing = false; key = KeyHere(); grabbed.Clear(); for (int i = 0; i < KeyPart.COUNT; i++) { grabbed[i] = Current.keys[key][i]; } original = false; }

        void Set(int part, float value) { Current.keys[key][part] = KeyPart.Degrees(part) ? Mathf.Round(value * 10f) / 10f : Mathf.Round(value * 1000f) / 1000f; Changed(); }

        // ---- The handles on the figure ----
        // 0 = sword hand, 1 = sword tip, 2 = left hand, 3 = right foot, 4 = left foot
        const int Grips = 5;
        Vector3 Handle(int which)
        {
            if (which > 2) { V f = Figure.FootAt(which - 3); return new Vector3(f.x, f.y, f.z); }
            if (which == 1 && Archer) { V tip = Figure.BowTip(); return new Vector3(tip.x, tip.y, tip.z); }
            Bone b = Figure.bones[which == 0 ? Sim.B_FISTS : which == 1 ? Sim.B_BLADE : Sim.B_FISTS + 1]; V p = which == 1 ? b.b : b.a; return new Vector3(p.x, p.y, p.z);
        }
        bool Has(int which) => which > 2 || (Archer ? true : which != 2 || (Timed ? Current.Value(KeyPart.GRIP, Figure.MoveClock(move, Mathf.Min(seconds, Length))) : Current.keys[0][KeyPart.GRIP]) < 0.5f);

        // The upper tip stays under the pointer: it can be anywhere on a ball around his hand, so look where the pointer meets that ball. Which side of the ball, nearer or further, is the side it was picked up on.
        Vector3 BowWay(Vector3 hand, Vector2 mouse)
        {
            Vector3 tip = Handle(1) - hand; V l = Figure.BowLimb(); float r = tip.magnitude; Vector3 eye = view.transform.position, look = (view.ViewportToWorldPoint(new Vector3(mouse.x / wide, 1f - mouse.y / 900f, 1f)) - eye).normalized;
            Vector3 off = eye + look * Vector3.Dot(hand - eye, look) - hand; float room = r * r - off.sqrMagnitude;
            Vector3 want = room <= 0f ? off : off + look * (Mathf.Sqrt(room) * (grabFar ? 1f : -1f)); return (Quaternion.FromToRotation(tip, want) * (new Vector3(l.x, l.y, l.z) - hand)).normalized; // the limbs curve, so the dot isn't straight up the bow
        }

        void Drag(Vector2 mouse)
        {
            Vector3 now = view.ViewportToWorldPoint(new Vector3(mouse.x / wide, 1f - mouse.y / 900f, grabDepth)), by = now - grabFrom;
            if (held > 2) // a foot moves over the ground. The other one stays where it is
            {
                if (!OnGround(mouse, grabFrom.y, out Vector3 spot)) { return; } V f = Figure.DragToFeet(Sim.Vec(spot.x - grabFrom.x, 0f, spot.z - grabFrom.z)); float side = held == 3 ? 1f : -1f;
                float sx = Mathf.Clamp(f.x, -0.8f, 0.8f), sz = Mathf.Clamp(f.z, -0.8f, 0.8f); Set(KeyPart.WIDE, Mathf.Clamp(grabbed[KeyPart.WIDE] + side * sx, -0.6f, 1.2f)); Set(KeyPart.FEETSIDE, Mathf.Clamp(grabbed[KeyPart.FEETSIDE] + sx * 0.5f, -0.6f, 0.6f));
                Set(KeyPart.LONG, Mathf.Clamp(grabbed[KeyPart.LONG] - side * sz, -1.2f, 1.2f)); Set(KeyPart.FEETAHEAD, Mathf.Clamp(grabbed[KeyPart.FEETAHEAD] + sz * 0.5f, -0.6f, 0.6f)); return;
            }
            if (held == 1)
            {
                Vector3 hand = Handle(Archer ? 2 : 0), way = Archer ? BowWay(hand, mouse + grabBeside) : (Handle(1) + by - hand).normalized; grabFrom = now;
                if (move == Sim.BOW_AIM) { Figure.TurnBowTo(Sim.Vec(way.x, way.y, way.z), Current.keys[key][KeyPart.TURN], out float tip, out float lean); Set(KeyPart.PITCH, Mathf.Clamp(tip, -88f, 88f)); if (Mathf.Abs(tip) < 80f) { Set(KeyPart.ROLL, lean); } return; }
                float up = Mathf.Asin(Mathf.Clamp(way.y, -1f, 1f)) * Mathf.Rad2Deg, round = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, turn = Current.keys[key][KeyPart.TURN], tilt = Current.keys[key][KeyPart.PITCH];
                // The same direction can be written as "turned round and tipped over the top". Keep whichever is closer to what is there now.
                float a = turn + Mathf.DeltaAngle(turn, round), b = turn + Mathf.DeltaAngle(turn, round + 180f), over = up >= 0f ? 180f - up : -180f - up;
                if (Mathf.Abs(tilt - up) + Mathf.Abs(a - turn) * 0.5f <= Mathf.Abs(tilt - over) + Mathf.Abs(b - turn) * 0.5f) { Set(KeyPart.TURN, a); Set(KeyPart.PITCH, up); } else { Set(KeyPart.TURN, b); Set(KeyPart.PITCH, over); }
                return;
            }
            V d = Figure.DragToPose(Sim.Vec(by.x, by.y, by.z)); int first = held == 0 ? KeyPart.SIDE : KeyPart.LSIDE;
            Set(first, Mathf.Clamp(grabbed[first] + d.x, -0.8f, 0.8f)); Set(first + 1, Mathf.Clamp(grabbed[first + 1] + d.y, 0.3f, 2.1f)); Set(first + 2, Mathf.Clamp(grabbed[first + 2] + d.z, -0.8f, held == 0 ? 0.85f : 1.05f));
        }

        // The spot on a level surface under the mouse
        bool OnGround(Vector2 mouse, float high, out Vector3 spot)
        {
            Vector3 eye = view.transform.position, way = view.ViewportToWorldPoint(new Vector3(mouse.x / wide, 1f - mouse.y / 900f, 1f)) - eye; spot = eye; if (way.y > -0.01f) { return false; } spot = eye + way * ((high - eye.y) / way.y); return (spot - eye).magnitude < 30f;
        }

        // ---- The screen ----
        void OnGUI()
        {
            if (!Open || Figure == null || view == null) { return; }
            float unit = Screen.height / 900f; GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(unit, unit, 1f)); wide = Screen.width / unit;
            if (small == null) { MakeStyles(); }
            Trails(); Handles(); Moves(); Sliders(); Timeline(); Mouse(Event.current);
            GUI.matrix = Matrix4x4.identity;
        }

        void MakeStyles()
        {
            small = new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleLeft }; centred = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }; strong = new GUIStyle(small) { fontSize = 16, fontStyle = FontStyle.Bold }; button = new GUIStyle(GUI.skin.button) { fontSize = 14 };
            disc = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f)); disc.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(15.5f - r))); }
            disc.Apply();
        }

        static void Fill(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }
        void Spot(Vector2 at, float size, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(at.x - size * 0.5f, at.y - size * 0.5f, size, size), disc); GUI.color = Color.white; }
        void Say(float x, float y, float w, string words, GUIStyle style, Color c) { GUI.color = c; GUI.Label(new Rect(x, y, w, 24f), words, style); GUI.color = Color.white; }
        bool Press(float x, float y, float w, string words, bool on, float h = 26f) { GUI.backgroundColor = on ? Teal : Color.white; bool hit = GUI.Button(new Rect(x, y, w, h), words, button); GUI.backgroundColor = Color.white; return hit; }

        bool OnScreen(Vector3 world, out Vector2 at) { Vector3 p = view.WorldToViewportPoint(world); at = new Vector2(p.x * wide, (1f - p.y) * 900f); return p.z > 0.1f; }

        // Dotted lines: where the sword tip and the hands travel. Dots further apart mean faster.
        void Trails()
        {
            if (Event.current.type != EventType.Repaint || !Timed) { return; }
            for (int i = 0; i + 2 < trail.Count; i += 3)
            {
                float when = i / 3f / Mathf.Max(1f, trail.Count / 3f - 1f), near = Mathf.Clamp01(1f - Mathf.Abs(when - Mathf.Min(seconds, Length) / Length) * 5f);
                for (int j = 0; j < 3; j++)
                {
                    if (j == 2 && !Has(2)) { continue; } V p = trail[i + j]; if (!OnScreen(new Vector3(p.x, p.y, p.z), out Vector2 at)) { continue; }
                    Color c = j == 0 ? Gold : j == 1 ? Teal : Pink; c.a = 0.30f + 0.65f * near; Spot(at, j == 0 ? 6f : 4.5f, c);
                }
            }
        }

        void Handles()
        {
            if (Event.current.type != EventType.Repaint) { return; }
            for (int i = 0; i < Grips; i++)
            {
                if (!Has(i) || !OnScreen(Handle(i), out Vector2 at)) { continue; }
                Spot(at, held == i ? 30f : 25f, new Color(0.06f, 0.05f, 0.12f, 0.85f)); Spot(at, held == i ? 24f : 18f, i == 0 ? Teal : i == 1 ? Gold : i == 2 ? Pink : Green);
            }
        }

        void Moves()
        {
            Fill(10f, 10f, 170f, 716f, Ink); Say(22f, 16f, 150f, "Moves", strong, Color.white);
            for (int k = 1; k < Kits.Length; k++) { if (Press(16f + (k - 1) * 53f, 44f, 51f, Kits[k], k == Kit) && k != Kit) { Settle(); key = 0; Select(FirstMoves[k]); playing = true; } }
            int[] shown = Kit == Sim.SPEAR ? SpearMoves : Archer ? BowMoves : SwordMoves; for (int i = 0; i < shown.Length; i++) { if (Press(20f, 76f + i * (Kit == Sim.SWORD ? 21f : 29f), 150f, Titles[shown[i]], shown[i] == move, Kit == Sim.SWORD ? 20f : 26f)) { Settle(); key = 0; Select(shown[i]); playing = true; } }
            if (Kit == Sim.SWORD) { if (Press(20f, 606f, 72f, "Yours", !enemySword)) { enemySword = false; } if (Press(98f, 606f, 72f, "Enemy", enemySword)) { enemySword = true; }
            if (Press(20f, 637f, 28f, "<", false)) { Choose(-1); } if (Press(142f, 637f, 28f, ">", false)) { Choose(1); }
            GUI.Label(new Rect(48f, 638f, 94f, 24f), ArtSet.SwordNames[Carried - 1], centred); }
            if (Press(20f, 690f, 150f, "Back to the fight (K)", false)) { End(); }
        }

        void Choose(int step)
        {
            int count = ArtSet.SwordNames.Length, next = (Carried - 1 + step + count) % count + 1; if (enemySword) { Figure.enemy_sword = next; } else { Figure.sword = next; }
            feel.Save(enemySword ? "enemy_sword" : "sword", next.ToString()); note = "Saved";
        }

        void Sliders()
        {
            float x = wide - 330f, y = 10f; float[] now = Current.keys[Mathf.Clamp(key, 0, Current.keys.Count - 1)];
            Fill(x, y, 320f, 716f, Ink); Say(x + 14f, y + 6f, 300f, Timed ? "Key pose " + (key + 1) + " of " + Current.keys.Count : "Pose", strong, Color.white); y += 34f;
            if (Archer)
            {
                if (Press(x + 14f, y, 142f, "Him", !onBow)) { onBow = false; } if (Press(x + 164f, y, 142f, "The bow", onBow)) { onBow = true; } y += 34f;
                if (onBow) { y = Group(move == Sim.BOW_AIM ? "Turn it from the aim" : "Which way it points", Gold, move == Sim.BOW_AIM ? Aimed : Bow, now, x, y); y = Group("Limbs and string", Gold, Limbs, now, x, y); if (move != Sim.BOW_AIM) { y = Group("While he carries it", Gold, Carried_, now, x, y); } y = Group("Hand that holds it", Pink, Holding, now, x, y); y = Buttons(x, y); return; }
            }
            y = Group("Body", Color.white, Body, now, x, y); if (Archer) { y = Group("Right hand", Teal, Free, now, x, y); y = Group("Bow hand", Pink, Holding, now, x, y); }
            else if (Kit == Sim.SPEAR) { y = Group("Right hand and spear", Teal, Spear, now, x, y); y = Group("Left hand", Pink, Ahead, now, x, y); }
            else { y = Group("Sword hand", Teal, Sword, now, x, y); y = Group("Left hand", Pink, Left, now, x, y); } y = Group("Legs", Green, Legs, now, x, y); Buttons(x, y);
        }

        bool onBow = true;

        float Buttons(float x, float y)
        {
            if (Press(x + 14f, y + 6f, 142f, original ? "Showing original" : "Show original", original)) { original = !original; stale = true; }
            if (Press(x + 164f, y + 6f, 142f, "Reset this move", false)) { Move first = Standard.Find(Sim.MoveNames[move]); if (first != null) { Remember(); file.Book.Put(first.Copy()); key = 0; Changed(); Settle(); note = "Back to the original. Undo brings yours back"; } }
            if (Press(x + 14f, y + 38f, 142f, "Undo (Cmd Z)", false)) { Step(undo, redo); } if (Press(x + 164f, y + 38f, 142f, "Redo", false)) { Step(redo, undo); }
            Say(x + 14f, y + 66f, 300f, file.Note.Length > 0 ? file.Note : note, small, file.Note.Length > 0 ? Gold : new Color(1f, 1f, 1f, 0.7f));
            return y;
        }

        float Group(string title, Color c, Slider[] sliders, float[] now, float x, float y)
        {
            Say(x + 14f, y, 200f, title, strong, c); y += 22f;
            foreach (Slider s in sliders)
            {
                bool apart = !Archer && s.part >= KeyPart.LSIDE && s.part <= KeyPart.LAHEAD && now[KeyPart.GRIP] > 0.99f; Color ink = apart ? new Color(1f, 1f, 1f, 0.35f) : new Color(1f, 1f, 1f, 0.92f);
                Say(x + 14f, y, 140f, s.label, small, ink); Say(x + 268f, y, 48f, s.high < 5f ? now[s.part].ToString("0.00") : now[s.part].ToString("0") + "°", small, ink);
                GUI.changed = false; float value = GUI.HorizontalSlider(new Rect(x + 156f, y + 7f, 106f, 16f), now[s.part], s.low, s.high);
                if (GUI.changed && !Mathf.Approximately(value, now[s.part]))
                {
                    if (slider != s.part) { slider = s.part; Remember(); playing = false; original = false; seconds = Timed ? Figure.MoveMoment(move, now[KeyPart.AT]) : 0f; } // sliders change the selected key, so show that one
                    Set(s.part, value);
                }
                y += 21f;
            }
            return y + 3f;
        }

        Rect Track => new Rect(210f, 800f, wide - 420f, 26f);

        void Timeline()
        {
            float top = 740f; Rect t = Track; Fill(190f, top, wide - 380f, 150f, Ink);
            Say(210f, top + 6f, 460f, (Kit > 1 ? Kits[Kit] + ": " : "") + Titles[move] + (Timed ? "    " + Mathf.Min(seconds, Length).ToString("0.00") + " of " + Length.ToString("0.00") + " s" : ""), strong, Color.white);
            if (!Timed) { Say(210f, top + 40f, 700f, "This is one held pose. Drag the dots or use the sliders.", small, Color.white); Tips(top); return; }
            float x = 210f, y = top + 34f; if (Press(x, y, 80f, playing ? "Pause" : "Play", false)) { playing = !playing; } x += 90f;
            foreach (float s in Speeds) { if (Press(x, y, 52f, s == 1f ? "Full" : s == 0.5f ? "1/2" : s == 0.25f ? "1/4" : "1/10", s == speed)) { speed = s; } x += 57f; }
            x += 16f; if (Press(x, y, 90f, "Add key", false)) { Remember(); int before = Current.keys.Count; playing = false; key = KeyHere(); if (Current.keys.Count == before) { undo.RemoveAt(undo.Count - 1); note = "There is already a key here"; } else { Changed(); Settle(); note = "New key pose"; } } x += 97f;
            if (Press(x, y, 90f, "Delete key", false)) { if (Current.keys.Count > 2) { Remember(); Current.keys.RemoveAt(key); key = Mathf.Min(key, Current.keys.Count - 1); Changed(); Settle(); note = "Key deleted"; } else { note = "A move needs at least two keys"; } }

            if (Sim.IsCut(move)) { x += 118f; Say(x - 18f, y, 60f, "Feet", small, Color.white); x += 26f; for (int i = 0; i < 3; i++) { if (Press(x, y, 74f, i == 0 ? "Step in" : i == 1 ? "Planted" : "Step back", Figure.stance == i)) { Figure.stance = i; stale = true; } x += 79f; } }

            Fill(t.x, t.y, t.width, t.height, Faint);
            if (move == Sim.BOW_AIM) { float full = t.x + t.width * Figure.MoveMoment(move, 1f) / Length; Fill(full, t.y, t.x + t.width - full, t.height, new Color(1f, 0.82f, 0.25f, 0.35f)); Say(t.x + 4f, t.y + 27f, 120f, "drawing", small, new Color(1f, 1f, 1f, 0.6f)); Say(full, t.y + 27f, 220f, "let go, and follow through", small, Gold); }
            else if (Sim.IsCut(move))
            {
                float a = t.x + t.width * Figure.MoveMoment(move, 1f) / Length, b = t.x + t.width * Figure.MoveMoment(move, 2f) / Length;
                Fill(a, t.y, b - a, t.height, new Color(1f, 0.35f, 0.3f, 0.45f)); Say(t.x + 4f, t.y + 27f, 120f, "wind up", small, new Color(1f, 1f, 1f, 0.6f)); Say(a, t.y + 27f, 90f, Kit == Sim.SPEAR ? "striking" : "cutting", small, new Color(1f, 0.6f, 0.55f)); Say(b + 8f, t.y + 27f, 120f, "recover", small, new Color(1f, 1f, 1f, 0.6f));
            }
            else if (Sim.IsShot(move)) { Say(t.x + 4f, t.y + 27f, 300f, move == Sim.BEATING ? "you clicked the dot" : move == Sim.NECK_SLICE || move == Sim.SLAIN ? "the last cut lands" : "you pressed the key", small, new Color(1f, 1f, 1f, 0.6f)); }
            else { Say(t.x + 4f, t.y + 27f, 200f, "right foot lands", small, new Color(1f, 1f, 1f, 0.6f)); Say(t.x + t.width * 0.5f, t.y + 27f, 200f, "left foot lands", small, new Color(1f, 1f, 1f, 0.6f)); }
            if (Event.current.type == EventType.Repaint) { for (int i = 0; i < Current.keys.Count; i++) { Vector2 at = KeyAt(i); if (i == key) { Spot(at, 24f, Color.white); } Spot(at, 17f, i == key ? Teal : Gold); } }
            Fill(t.x + t.width * Mathf.Min(seconds, Length) / Length - 1f, t.y - 5f, 2f, t.height + 10f, Color.white);
            Tips(top);
        }

        void Tips(float top) { Say(210f, top + 118f, wide - 430f, "Drag the dots on him to pose; between two keys, that makes a new one. Drag empty space to look around, scroll to zoom. Space: play. Arrows: next key.", small, new Color(1f, 1f, 1f, 0.7f)); }

        Vector2 KeyAt(int i) { Rect t = Track; return new Vector2(t.x + t.width * Figure.MoveMoment(move, Current.keys[i][KeyPart.AT]) / Length, t.y + t.height * 0.5f); }

        void Mouse(Event e)
        {
            Vector2 m = e.mousePosition; bool panel = m.x < 185f && m.y < 730f || m.x > wide - 332f && m.y < 728f || m.y > 738f && m.x > 188f && m.x < wide - 188f;
            if (e.rawType == EventType.MouseUp) { held = -1; slider = -1; turning = scrubbing = sliding = false; Settle(); return; }
            if (e.type == EventType.ScrollWheel && !panel) { distance = Mathf.Clamp(distance * (1f + e.delta.y * 0.03f), 1.2f, 9f); e.Use(); return; }
            if (e.type == EventType.MouseDown)
            {
                if (Timed && Track.Contains(m))
                {
                    for (int i = 0; i < Current.keys.Count; i++) { if (Mathf.Abs(KeyAt(i).x - m.x) < 11f) { Select(i, true); if (e.button == 0) { sliding = true; grabFrom = m; grabbed[KeyPart.AT] = 0f; } e.Use(); return; } }
                    scrubbing = true; playing = false; seconds = Mathf.Clamp01((m.x - Track.x) / Track.width) * Length; e.Use(); return;
                }
                if (panel) { return; }
                if (e.button == 0)
                {
                    int best = -1; float near = 26f; for (int i = 0; i < Grips; i++) { if (Has(i) && OnScreen(Handle(i), out Vector2 at) && (at - m).magnitude < near) { near = (at - m).magnitude; best = i; } }
                    if (best >= 0)
                    {
                        if (seconds > Length) { seconds = Length; } Vector3 spot = Vector3.zero; if (best > 2 && !OnGround(m, Handle(best).y, out spot)) { note = "Look from a little higher up to move a foot"; e.Use(); return; }
                        StartEdit(); held = best; if (Archer) { if (best == 1) { onBow = true; } else if (best != 2) { onBow = false; } } if (best == 1 && Archer && OnScreen(Handle(1), out Vector2 dot)) { grabBeside = dot - m; grabFar = Vector3.Dot(Handle(1) - Handle(2), Handle(2) - view.transform.position) > 0f; } grabDepth = view.WorldToViewportPoint(Handle(best)).z; grabFrom = view.ViewportToWorldPoint(new Vector3(m.x / wide, 1f - m.y / 900f, grabDepth)); if (best > 2) { grabFrom = spot; } e.Use(); return;
                    }
                }
                turning = true; e.Use(); return;
            }
            if (e.type != EventType.MouseDrag) { return; }
            if (held >= 0) { Drag(m); e.Use(); }
            else if (scrubbing) { seconds = Mathf.Clamp01((m.x - Track.x) / Track.width) * Length; e.Use(); }
            else if (sliding) { SlideKey(m); e.Use(); }
            else if (turning) { yaw += e.delta.x * 0.4f; pitch = Mathf.Clamp(pitch + e.delta.y * 0.3f, -25f, 80f); e.Use(); }
        }

        // Moves a key pose in time, between its neighbours. The first and last keys of a cut stay where they are, so it still starts and ends at rest.
        void SlideKey(Vector2 m)
        {
            List<float[]> keys = Current.keys; if (Mathf.Abs(m.x - grabFrom.x) < 3f && grabbed[KeyPart.AT] == 0f) { return; }
            if ((Sim.IsCut(move) || Sim.IsShot(move) || move == Sim.BOW_AIM) && (key == 0 || key == keys.Count - 1)) { note = "The first and last key stay put"; return; }
            if (grabbed[KeyPart.AT] == 0f) { grabbed[KeyPart.AT] = 1f; Remember(); }
            float clock = Figure.MoveClock(move, Mathf.Clamp01((m.x - Track.x) / Track.width) * Length), low = key > 0 ? keys[key - 1][KeyPart.AT] + 0.02f : 0f, high = key < keys.Count - 1 ? keys[key + 1][KeyPart.AT] - 0.02f : 0.98f;
            Set(KeyPart.AT, Mathf.Clamp(clock, low, high)); seconds = Figure.MoveMoment(move, keys[key][KeyPart.AT]);
        }
    }
}
