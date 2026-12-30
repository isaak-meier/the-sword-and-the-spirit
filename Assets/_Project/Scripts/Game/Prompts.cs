using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace SwordAndSpirit.Game
{
    /// <summary>What every button is called on whatever is in the player's hands right now.</summary>
    class Prompts
    {
        readonly PlayerControls hands; public Prompts(PlayerControls hands) { this.hands = hands; }
        bool Pad => hands.UsingPad;
        bool Sony => hands.Pad is DualShockGamepad;
        bool Left => hands.Lefty > 0;
        string Pick(string right, string left, string xbox, string sony) => Pad ? Sony ? sony : xbox : Left ? left : right;

        public string Move => Pick("WASD", "Arrows", "Left stick", "Left stick");
        public string Look => Pick("Mouse", "Mouse", "Right stick", "Right stick");
        public string Light => Pad ? Sony ? "R2" : "RT" : hands.Lefty == 2 ? "Right click" : "Left click";
        public string Guard => Pad ? Sony ? "L2" : "LT" : hands.Lefty == 2 ? "Left click" : "Right click";
        public string Shoot => Pad ? Sony ? "R2" : "RT" : hands.Lefty == 2 ? "right click" : "left click";
        public string Aim => Pad ? Sony ? "L2" : "LT" : hands.Lefty == 2 ? "left click" : "right click";
        public string Finish => Pick("E", "Return", "Y", "Triangle");
        public string Thrust => Pick("Q", "Period", "B", "Circle");
        public string Dash => Pick("Shift", "Right Shift", "X", "Square");
        public string Jump => Pick("Space", "Right Option", "A", "Cross");
        public string Swap => Pick("Tab", "Backslash", "View", "Create");
        public string Practice => Pick("P", "P", "Menu", "Options");
        public string Partner => Pick("T", "O", "D-pad up", "D-pad up");
        public string Foes => Pick("R", "I", "D-pad down", "D-pad down");
        public string Help => Pick("H", "H", "Click left stick", "Click left stick");
        public string Weapons => Pick("1 2 3 weapons", "8 9 0 weapons", "LB, RB: weapons", "L1, R1: weapons");
        public string Spells => Pick("1 2 3 or scroll: pick a spell", "8 9 0 or scroll: pick a spell", "LB, RB: pick a spell", "L1, R1: pick a spell");
        public string Sides => Pick("Hold A, D or S", "Hold left, right or down", "Stick left, right or down", "Stick left, right or down");

        public string Throws => Pick("W knocks him away, standing still pops him up, S throws him straight up", "Up knocks him away, standing still pops him up, down throws him straight up", "Stick forward knocks him away, still pops him up, back throws him straight up", "Stick forward knocks him away, still pops him up, back throws him straight up");
        public string PageKeys => Pick("1 2 3: turn to a page, again for its next card", "8 9 0: turn to a page, again for its next card", "D-pad left, right: turn the page", "D-pad left, right: turn the page");
        public string AllCards => Pick("Scroll: next card", "Scroll: next card", "D-pad up, down: choose a card", "D-pad up, down: choose a card");

        public string Link => Pick("F", "Comma", "RB", "R1");
        public string Unlink => Pick("X", "Semicolon", "LB", "L1");
        public string LinkFast => Pick("hold F and type page, card: 1 3, 2 1, 3 3...", "hold Comma and type page, card: 8 0, 9 8...", "hold RB: X, Y, B, A, LT, RT are the cards on the page", "hold R1: Square, Triangle, Circle, Cross, L2, R2 are the cards on the page");
        public string Players => Pick("M", "M", "Hold Menu", "Hold Options");

        /// <summary>The number in front of a weapon or a spell. A controller has none.</summary>
        public string Slot(int i) => Pad ? "" : (Left ? i == 0 ? "8" : i == 1 ? "9" : "0" : (i + 1).ToString()) + "  ";

        static readonly string[] Letters = { "W", "S", "A", "D" }, Arrows = { "\u2191", "\u2193", "\u2190", "\u2192" };
        /// <summary>The four ways to dodge, in the order the simulation counts them: up, down, left, right.</summary>
        public string[] Ways => Pad || Left ? Arrows : Letters;
    }
}
