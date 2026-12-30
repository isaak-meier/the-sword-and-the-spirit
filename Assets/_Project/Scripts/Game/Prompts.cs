using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace SwordAndSpirit.Game
{
    /// <summary>What every button is called on whatever is in the player's hands right now.</summary>
    static class Prompts
    {
        static bool Pad => PlayerControls.UsingPad;
        static bool Sony => Gamepad.current is DualShockGamepad;
        static bool Left => PlayerControls.Lefty > 0;
        static string Pick(string right, string left, string xbox, string sony) => Pad ? Sony ? sony : xbox : Left ? left : right;

        public static string Move => Pick("WASD", "Arrows", "Left stick", "Left stick");
        public static string Look => Pick("Mouse", "Mouse", "Right stick", "Right stick");
        public static string Light => Pad ? Sony ? "R2" : "RT" : PlayerControls.Lefty == 2 ? "Right click" : "Left click";
        public static string Guard => Pad ? Sony ? "L2" : "LT" : PlayerControls.Lefty == 2 ? "Left click" : "Right click";
        public static string Shoot => Pad ? Sony ? "R2" : "RT" : PlayerControls.Lefty == 2 ? "right click" : "left click";
        public static string Aim => Pad ? Sony ? "L2" : "LT" : PlayerControls.Lefty == 2 ? "left click" : "right click";
        public static string Finish => Pick("E", "Return", "Y", "Triangle");
        public static string Thrust => Pick("Q", "Period", "B", "Circle");
        public static string Dash => Pick("Shift", "Right Shift", "X", "Square");
        public static string Jump => Pick("Space", "Right Option", "A", "Cross");
        public static string Swap => Pick("Tab", "Backslash", "View", "Create");
        public static string Practice => Pick("P", "P", "Menu", "Options");
        public static string Partner => Pick("T", "O", "D-pad up", "D-pad up");
        public static string Foes => Pick("R", "I", "D-pad down", "D-pad down");
        public static string Help => Pick("H", "H", "D-pad down", "D-pad down");
        public static string Weapons => Pick("1 2 3 weapons", "8 9 0 weapons", "LB, RB: weapons", "L1, R1: weapons");
        public static string Spells => Pick("1 2 3 or scroll: pick a spell", "8 9 0 or scroll: pick a spell", "LB, RB: pick a spell", "L1, R1: pick a spell");
        public static string Sides => Pick("Hold A, D or S", "Hold left, right or down", "Stick left, right or down", "Stick left, right or down");

        public static string Cards => Pick("1 2 3 4", "8 9 0 -", "D-pad", "D-pad");
        public static string CardMode => Pick("V", "V", "Left stick click", "L3");
        /// <summary>The key for a page, a pattern or a card.</summary>
        public static string CardKey(int i) => Pad ? i == 0 ? "\u2190" : i == 1 ? "\u2191" : i == 2 ? "\u2192" : "\u2193" : Left ? i == 0 ? "8" : i == 1 ? "9" : i == 2 ? "0" : "-" : (i + 1).ToString();

        /// <summary>The number in front of a weapon or a spell. A controller has none.</summary>
        public static string Slot(int i) => Pad ? "" : (Left ? i == 0 ? "8" : i == 1 ? "9" : "0" : (i + 1).ToString()) + "  ";

        static readonly string[] Letters = { "W", "S", "A", "D" }, Arrows = { "\u2191", "\u2193", "\u2190", "\u2192" };
        /// <summary>The four ways to dodge, in the order the simulation counts them: up, down, left, right.</summary>
        public static string[] Ways => Pad || Left ? Arrows : Letters;
    }
}
