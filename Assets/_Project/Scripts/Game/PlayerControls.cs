using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SwordAndSpirit.Game
{
    /// <summary>Turns keyboard, mouse and controller into the simulation's controls. All of them work at the same time.</summary>
    static class PlayerControls
    {
        const float DegreesPerMouseCount = 0.07f;

        /// <summary>One way to lay the keys out. Several keys can do the same thing.</summary>
        class Layout { public Key[] up, down, left, right, finish, thrust, dash, jump, foes, swap, partner, one, two, three; }

        // The left hand on WASD, the right hand on the mouse
        static readonly Layout RightHanded = new Layout
        {
            up = new[] { Key.W }, down = new[] { Key.S }, left = new[] { Key.A }, right = new[] { Key.D }, finish = new[] { Key.E }, thrust = new[] { Key.Q }, dash = new[] { Key.LeftShift }, jump = new[] { Key.Space },
            foes = new[] { Key.R }, swap = new[] { Key.Tab }, partner = new[] { Key.T }, one = new[] { Key.Digit1 }, two = new[] { Key.Digit2 }, three = new[] { Key.Digit3 }
        };

        // The right hand on the arrow keys and what lies around them, the left hand on the mouse. The second keys are for keyboards where the arrows stand apart.
        static readonly Layout LeftHanded = new Layout
        {
            up = new[] { Key.UpArrow }, down = new[] { Key.DownArrow }, left = new[] { Key.LeftArrow }, right = new[] { Key.RightArrow }, finish = new[] { Key.Slash, Key.Enter, Key.End }, thrust = new[] { Key.Period, Key.Delete },
            dash = new[] { Key.RightShift, Key.PageDown }, jump = new[] { Key.RightAlt, Key.RightCtrl, Key.Numpad0, Key.Space }, foes = new[] { Key.I, Key.R }, swap = new[] { Key.Backslash, Key.Tab }, partner = new[] { Key.O, Key.T },
            one = new[] { Key.Digit8, Key.Digit1, Key.Numpad1 }, two = new[] { Key.Digit9, Key.Digit2, Key.Numpad2 }, three = new[] { Key.Digit0, Key.Digit3, Key.Numpad3 }
        };

        /// <summary>True while the last thing touched was a controller. The words on screen follow it.</summary>
        public static bool UsingPad { get; private set; }

        /// <summary>0 = right-handed, 1 = arrow keys, 2 = arrow keys and the mouse buttons swapped.</summary>
        public static int Lefty { get; private set; }

        public static void CaptureMouse(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        static Layout Keys => Lefty > 0 ? LeftHanded : RightHanded;
        static bool Pressed(Key[] keys) { Keyboard k = Keyboard.current; if (k == null) { return false; } foreach (Key key in keys) { if (k[key].wasPressedThisFrame) { return true; } } return false; }
        static bool Held(Key[] keys) { Keyboard k = Keyboard.current; if (k == null) { return false; } foreach (Key key in keys) { if (k[key].isPressed) { return true; } } return false; }

        public static bool PartnerPressed(bool padToo) => Pressed(Keys.partner) || (padToo && Gamepad.current != null && Gamepad.current.dpad.up.wasPressedThisFrame);
        public static bool PracticePressed() => Pressed(new[] { Key.P }) || (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        public static bool CombosPressed() => Pressed(new[] { Key.C });
        public static bool LeftyPressed() => Pressed(new[] { Key.L });
        public static bool HelpPressed(bool padToo) => Pressed(new[] { Key.H }) || (padToo && Gamepad.current != null && Gamepad.current.dpad.down.wasPressedThisFrame);

        /// <summary>Notices which device is in use. Call once a frame, before anything asks.</summary>
        public static void Watch(int lefty)
        {
            Lefty = Mathf.Clamp(lefty, 0, 2); Keyboard k = Keyboard.current; Mouse m = Mouse.current; Gamepad g = Gamepad.current;
            if (g == null) { UsingPad = false; return; }
            if (g.leftStick.ReadValue().magnitude > 0.35f || g.rightStick.ReadValue().magnitude > 0.35f || g.leftTrigger.isPressed || g.rightTrigger.isPressed || Any(g)) { UsingPad = true; }
            else if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || (Cursor.lockState == CursorLockMode.Locked && m.delta.ReadValue().sqrMagnitude > 30f)))) { UsingPad = false; }
        }

        static bool Any(Gamepad g) => g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed || g.rightStickButton.isPressed || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed || g.dpad.ReadValue().sqrMagnitude > 0f;

        public static Controls Read(Sim sim, float dt) { var c = new Controls(); ReadKeys(sim, ref c); ReadMouse(sim, ref c); ReadPad(sim, dt, ref c); return c; }

        static void ReadKeys(Sim sim, ref Controls c)
        {
            if (Keyboard.current == null) { return; } Layout k = Keys;
            c.moveX = (Held(k.right) ? 1f : 0f) - (Held(k.left) ? 1f : 0f); c.moveY = (Held(k.up) ? 1f : 0f) - (Held(k.down) ? 1f : 0f);
            c.heavy = Pressed(k.finish); c.thrust = Pressed(k.thrust); c.thrustHeld = Held(k.thrust); c.dash = Pressed(k.dash); c.sink = Held(k.dash); c.jump = Pressed(k.jump); c.jumpHeld = Held(k.jump);
            c.foes = Pressed(k.foes); c.swap = Pressed(k.swap);
            if (Pressed(k.one)) { c.spell = 1; c.weapon = Sim.SWORD; } if (Pressed(k.two)) { c.spell = 2; c.weapon = Sim.BOW; } if (Pressed(k.three)) { c.spell = 3; c.weapon = Sim.SPEAR; } c.card = c.spell;
            if (Keyboard.current.escapeKey.wasPressedThisFrame) { CaptureMouse(false); }
        }

        static void ReadMouse(Sim sim, ref Controls c)
        {
            Mouse m = Mouse.current; if (m == null) { return; } ButtonControl strike = Lefty == 2 ? m.rightButton : m.leftButton, guard = Lefty == 2 ? m.leftButton : m.rightButton;
            if (Cursor.lockState != CursorLockMode.Locked) { if (m.leftButton.wasPressedThisFrame) { CaptureMouse(true); } return; }
            Vector2 d = m.delta.ReadValue() * (DegreesPerMouseCount * sim.mouse_sens); c.lookX = d.x; c.lookY = d.y; c.mouseLook = true;
            c.light = strike.wasPressedThisFrame; c.lightHeld = strike.isPressed; c.block = guard.isPressed;
            float wheel = m.scroll.ReadValue().y; if (wheel != 0f && sim.Magic()) { c.cardStep = wheel < 0f ? 1 : -1; } else if (wheel != 0f) { c.spell = (sim.spell + (wheel < 0f ? 1 : Sim.SPELLS - 1)) % Sim.SPELLS + 1; }
        }

        // Left trigger guards, right trigger strikes, whatever is in his hands, so the right thumb can stay on the camera. The shoulders change weapon or spell.
        static void ReadPad(Sim sim, float dt, ref Controls c)
        {
            Gamepad g = Gamepad.current; if (g == null) { return; } c.pad = UsingPad; bool deadly = sim.doomer != null, mage = sim.mageMode, cards = mage && sim.Magic(), blade = cards || (!mage && sim.weapon != Sim.BOW);
            Vector2 move = DeadZone(g.leftStick.ReadUnprocessedValue()), look = DeadZone(g.rightStick.ReadUnprocessedValue());
            if (deadly) { move = OneWay(move); } // one way or another, never in between
            if (move.sqrMagnitude > 0f) { c.moveX = move.x; c.moveY = move.y; }
            if (look.sqrMagnitude > 0f) { c.lookX += look.x * look.magnitude * sim.stick_sens * dt; c.lookY += look.y * look.magnitude * sim.stick_sens * (deadly ? 1f : 0.6f) * dt; c.mouseLook = false; }
            ButtonControl guard = g.leftTrigger, strike = g.rightTrigger, dash = g.buttonWest, thrust = g.buttonEast, aim = g.rightStickButton; // the stick can be held down and still aim

            c.light |= strike.wasPressedThisFrame; c.lightHeld |= strike.isPressed; c.block |= guard.isPressed;
            c.heavy |= g.buttonNorth.wasPressedThisFrame;
            c.thrust |= blade && (thrust.wasPressedThisFrame || aim.wasPressedThisFrame); c.thrustHeld |= blade && (thrust.isPressed || aim.isPressed);
            c.dash |= dash.wasPressedThisFrame; c.sink |= dash.isPressed; c.jump |= g.buttonSouth.wasPressedThisFrame; c.jumpHeld |= g.buttonSouth.isPressed;
            c.swap |= g.selectButton.wasPressedThisFrame; c.foes |= g.dpad.down.wasPressedThisFrame && !sim.Fighting() && !cards;
            if (cards)
            {
                // Left and right turn the page, up and down go through the cards on it
                if (g.dpad.left.wasPressedThisFrame) { c.card = (sim.spell + Sim.Pages.Length - 1) % Sim.Pages.Length + 1; } if (g.dpad.right.wasPressedThisFrame) { c.card = (sim.spell + 1) % Sim.Pages.Length + 1; }
                if (g.dpad.down.wasPressedThisFrame || g.rightShoulder.wasPressedThisFrame) { c.cardOn = 1; } if (g.dpad.up.wasPressedThisFrame || g.leftShoulder.wasPressedThisFrame) { c.cardOn = -1; } return;
            }

            int step = (g.rightShoulder.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame ? 1 : 0) - (g.leftShoulder.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame ? 1 : 0); if (step == 0) { return; }
            if (mage) { c.spell = (sim.spell + step + Sim.SPELLS) % Sim.SPELLS + 1; } else { c.weapon = (sim.weapon - 1 + step + Sim.WEAPONS) % Sim.WEAPONS + 1; }
        }

        static Vector2 OneWay(Vector2 v) => v.magnitude < 0.6f ? Vector2.zero : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0f) : new Vector2(0f, Mathf.Sign(v.y));

        static Vector2 DeadZone(Vector2 v)
        {
            float m = v.magnitude;
            return m < 0.15f ? Vector2.zero : v / m * Mathf.Clamp01((m - 0.15f) / 0.8f);
        }
    }
}
