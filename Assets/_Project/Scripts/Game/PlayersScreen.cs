using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// Who is playing? Everyone moves their own name to a team and a fighter, with whatever they are holding. The fight waits meanwhile.
    /// Also draws the lines between the pieces of the screen.
    /// </summary>
    class PlayersScreen : MonoBehaviour
    {
        /// <summary>Something a person can hold. seat: -1 = not playing, 0 and 1 = the teal swordsman and mage, 2 and 3 = the red ones</summary>
        public class Hands { public Gamepad pad; public string name; public int seat = -1; public Vector2 was; public float nudged = 9f; }

        static readonly Color Teal = new Color(0.13f, 0.55f, 0.60f), Red = new Color(0.66f, 0.12f, 0.20f), Gold = new Color(1f, 0.82f, 0.25f), Night = new Color(0.08f, 0.07f, 0.16f);
        static readonly string[] Seats = { "Swordsman", "Mage", "Swordsman", "Mage" };

        readonly List<Hands> all = new List<Hands>(); GUIStyle text; int lines = 1; bool stackedLines; string why = "";

        public bool Open { get; private set; }
        public bool Stacked { get; private set; }
        /// <summary>Everyone who has a seat, in the order of the seats: teal first.</summary>
        public List<Hands> Seated() { var here = new List<Hands>(); for (int i = 0; i < 4; i++) { Hands h = At(i); if (h != null) { here.Add(h); } } return here; }

        public void Begin(bool stacked, string reason = "")
        {
            Open = true; Stacked = stacked; why = reason; bool first = all.Count == 0; Plug(); if (!first) { return; }
            all[0].seat = 0; if (all.Count > 1) { all[1].seat = 2; } // the usual thing: one against the other
        }
        public void End() { Open = false; }

        /// <summary>How many pieces the screen is in, for the lines between them.</summary>
        public void Divide(int count, bool stacked) { lines = count; stackedLines = stacked; }

        // Notices controllers that come and go
        void Plug()
        {
            if (all.Count == 0) { all.Add(new Hands { name = "Keyboard + mouse" }); }
            for (int i = all.Count - 1; i > 0; i--) { if (!all[i].pad.added) { all.RemoveAt(i); } }
            foreach (Gamepad pad in Gamepad.all) { if (!all.Exists(h => h.pad == pad)) { all.Add(new Hands { pad = pad }); } }
            for (int i = 1; i < all.Count; i++) { all[i].name = all.Count > 2 ? "Controller " + i : "Controller"; }
        }

        Hands At(int seat) => all.Find(h => h.seat == seat);

        /// <returns>1 = go, -1 = never mind, 0 = still choosing</returns>
        public int Tick()
        {
            Plug(); int say = 0;
            foreach (Hands h in all)
            {
                h.nudged += Time.unscaledDeltaTime; Vector2 way = Vector2.zero; bool go = false, back = false, turn = false;
                if (h.pad == null)
                {
                    Keyboard k = Keyboard.current; if (k == null) { continue; } bool P(Key key) => k[key].wasPressedThisFrame;
                    way = new Vector2((P(Key.D) || P(Key.RightArrow) ? 1 : 0) - (P(Key.A) || P(Key.LeftArrow) ? 1 : 0), (P(Key.W) || P(Key.UpArrow) ? 1 : 0) - (P(Key.S) || P(Key.DownArrow) ? 1 : 0)); go = P(Key.Enter) || P(Key.Space); back = P(Key.Escape) || P(Key.M); turn = P(Key.V);
                }
                else
                {
                    Vector2 now = h.pad.leftStick.ReadValue() + h.pad.dpad.ReadValue(); now = new Vector2(Mathf.Abs(now.x) > 0.55f ? Mathf.Sign(now.x) : 0f, Mathf.Abs(now.y) > 0.55f ? Mathf.Sign(now.y) : 0f); if (now.x != h.was.x) { way.x = now.x; } if (now.y != h.was.y) { way.y = now.y; } h.was = now;
                    go = h.pad.buttonSouth.wasPressedThisFrame; back = h.pad.buttonEast.wasPressedThisFrame; turn = h.pad.buttonNorth.wasPressedThisFrame;
                }
                if (way.x != 0f) { Across(h, (int)way.x); } else if (way.y != 0f && h.seat >= 0) { Trade(h, h.seat ^ 1); }
                if (turn) { Stacked = !Stacked; } if (back) { say = -1; } if (go) { if (h.seat < 0) { Sit(h); } else { say = 1; } }
            }
            return say;
        }

        // Teal is on the left, red on the right, and whoever sits out is in the middle
        void Across(Hands h, int way)
        {
            int at = h.seat < 0 ? 0 : h.seat < 2 ? -1 : 1, to = Mathf.Clamp(at + way, -1, 1); if (to == at) { return; } if (to == 0) { h.seat = -1; h.nudged = 0f; return; }
            int first = to < 0 ? 0 : 2; for (int i = 0; i < 2; i++) { if (At(first + i) == null) { h.seat = first + i; h.nudged = 0f; return; } }
        }
        void Trade(Hands h, int seat) { Hands other = At(seat); if (other != null) { other.seat = h.seat; other.nudged = 0f; } h.seat = seat; h.nudged = 0f; }
        void Sit(Hands h) { foreach (int seat in new[] { 0, 2, 1, 3 }) { if (At(seat) == null) { h.seat = seat; h.nudged = 0f; return; } } }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) { return; } GUI.depth = -10; float w = Screen.width, h = Screen.height, unit = Mathf.Min(h / 900f, w / 1300f); if (text == null) { text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold }; }
            float thin = 4f * unit; if (lines > 1) { if (lines > 2 || !stackedLines) { Box(w * 0.5f - thin * 0.5f, 0f, thin, h, Night); } if (lines > 2 || stackedLines) { Box(0f, h * 0.5f - thin * 0.5f, w, thin, Night); } if (lines == 3) { Box(w * 0.5f, h * 0.5f, w * 0.5f, h * 0.5f, Night); Say(w * 0.75f, h * 0.75f, unit, "The Sword & The Spirit", 30f, new Color(1f, 1f, 1f, 0.5f)); } }
            if (!Open) { return; }

            Box(0f, 0f, w, h, new Color(Night.r, Night.g, Night.b, 0.86f)); Say(w * 0.5f, h * 0.5f - 330f * unit, unit, "Who is playing?", 52f, Color.white); Say(w * 0.5f, h * 0.5f - 278f * unit, unit, why.Length > 0 ? why : all.Count > 1 ? "Opposite teams to fight, the same team to fight side by side" : "Plug in or switch on a controller, and it shows up here", 20f, new Color(1f, 1f, 1f, 0.75f));
            float wide = 330f * unit, tall = 150f * unit, gap = 20f * unit; for (int seat = 0; seat < 4; seat++)
            {
                bool red = seat > 1; float x = w * 0.5f + (red ? 210f * unit : -210f * unit - wide), y = h * 0.5f - 200f * unit + (seat % 2) * (tall + gap); Hands who = At(seat); Color c = red ? Red : Teal; c.a = who != null ? 0.95f : 0.35f; Box(x, y, wide, tall, c); if (who != null) { Box(x, y + tall - 5f * unit, wide, 5f * unit, Gold); }
                Say(x + wide * 0.5f, y + 38f * unit, unit, Seats[seat], 26f, new Color(1f, 1f, 1f, who != null ? 1f : 0.6f)); if (who != null) { Name(who, x + wide * 0.5f, y + 98f * unit, unit); } else { Say(x + wide * 0.5f, y + 98f * unit, unit, "computer", 20f, new Color(1f, 1f, 1f, 0.45f)); }
            }
            Say(w * 0.5f - 375f * unit, h * 0.5f - 222f * unit, unit, "Teal", 22f, new Color(0.5f, 0.95f, 0.98f)); Say(w * 0.5f + 375f * unit, h * 0.5f - 222f * unit, unit, "Red", 22f, new Color(1f, 0.5f, 0.55f)); Say(w * 0.5f, h * 0.5f - 222f * unit, unit, "Not playing", 22f, new Color(1f, 1f, 1f, 0.6f));
            int row = 0; foreach (Hands who in all) { if (who.seat < 0) { Name(who, w * 0.5f, h * 0.5f - 160f * unit + row * 70f * unit, unit); row++; } }

            int many = Seated().Count; for (int i = 0; i < many; i++) { Rect r = Player.Piece(i, many, Stacked); float sw = 120f * unit, sh = 72f * unit; Box(w * 0.5f - sw * 0.5f + r.x * sw + 1.5f * unit, h * 0.5f + 160f * unit + r.y * sh + 1.5f * unit, r.width * sw - 3f * unit, r.height * sh - 3f * unit, Seated()[i].seat > 1 ? Red : Teal); }
            Say(w * 0.5f, h * 0.5f + 258f * unit, unit, many == 0 ? "Somebody has to play" : many == 1 ? "One player" : many + " players" + (many == 2 ? Stacked ? ", one above the other" : ", side by side" : ""), 20f, Color.white);
            Say(w * 0.5f, h * 0.5f + 312f * unit, unit, "Left, right: team      Up, down: swordsman or mage" + (many == 2 ? "      V or Y: split the other way" : ""), 19f, new Color(1f, 1f, 1f, 0.8f)); Say(w * 0.5f, h * 0.5f + 350f * unit, unit, "Space or A: start      Esc or B: back", 24f, Gold);
        }

        void Name(Hands who, float x, float y, float unit) { float pop = 1f + 0.18f * Mathf.Clamp01(1f - who.nudged / 0.18f), wide = 250f * unit * pop, tall = 48f * unit * pop; Box(x - wide * 0.5f, y - tall * 0.5f, wide, tall, Color.white); Say(x, y, unit * pop, who.name, 21f, Night); }
        static void Box(float x, float y, float w, float h, Color c) { GUI.color = c; GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture); GUI.color = Color.white; }
        void Say(float x, float y, float unit, string words, float size, Color c) { text.fontSize = Mathf.RoundToInt(size * unit); GUI.color = c; GUI.Label(new Rect(x - 900f * unit, y - 50f * unit, 1800f * unit, 100f * unit), words, text); GUI.color = Color.white; }
    }
}
