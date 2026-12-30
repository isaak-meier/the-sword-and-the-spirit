using SwordAndSpirit.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SwordAndSpirit.Game
{
    /// <summary>
    /// Turns one person's keyboard, mouse and controller into the simulation's controls. Alone, everything that is plugged in works at the same time.
    /// In split screen everyone has either the keyboard and mouse or one controller.
    /// </summary>
    class PlayerControls
    {
        const float DegreesPerMouseCount = 0.07f;

        /// <summary>One way to lay the keys out. Several keys can do the same thing.</summary>
        class Layout { public Key[] up, down, left, right, finish, thrust, dash, jump, foes, swap, partner, one, two, three, four, five, six, link, unlink; }

        // The left hand on WASD, the right hand on the mouse
        static readonly Layout RightHanded = new Layout
        {
            up = new[] { Key.W }, down = new[] { Key.S }, left = new[] { Key.A }, right = new[] { Key.D }, finish = new[] { Key.E }, thrust = new[] { Key.Q }, dash = new[] { Key.LeftShift }, jump = new[] { Key.Space },
            foes = new[] { Key.R }, swap = new[] { Key.Tab }, partner = new[] { Key.T }, one = new[] { Key.Digit1 }, two = new[] { Key.Digit2 }, three = new[] { Key.Digit3 }, four = new[] { Key.Digit4 }, five = new[] { Key.Digit5 }, six = new[] { Key.Digit6 }, link = new[] { Key.F }, unlink = new[] { Key.X }
        };

        // The right hand on the arrow keys and what lies around them, the left hand on the mouse. The second keys are for keyboards where the arrows stand apart.
        static readonly Layout LeftHanded = new Layout
        {
            up = new[] { Key.UpArrow }, down = new[] { Key.DownArrow }, left = new[] { Key.LeftArrow }, right = new[] { Key.RightArrow }, finish = new[] { Key.Slash, Key.Enter, Key.End }, thrust = new[] { Key.Period, Key.Delete },
            dash = new[] { Key.RightShift, Key.PageDown }, jump = new[] { Key.RightAlt, Key.RightCtrl, Key.Numpad0, Key.Space }, foes = new[] { Key.I, Key.R }, swap = new[] { Key.Backslash, Key.Tab }, partner = new[] { Key.O, Key.T },
            one = new[] { Key.Digit8, Key.Digit1, Key.Numpad1 }, two = new[] { Key.Digit9, Key.Digit2, Key.Numpad2 }, three = new[] { Key.Digit0, Key.Digit3, Key.Numpad3 }, four = new[] { Key.Minus, Key.Digit4, Key.Numpad4 }, five = new[] { Key.Equals, Key.Digit5, Key.Numpad5 }, six = new[] { Key.Backspace, Key.Digit6, Key.Numpad6 }, link = new[] { Key.Comma, Key.F }, unlink = new[] { Key.Semicolon, Key.X }
        };

        readonly bool everything, keys; readonly Gamepad own; float menuHeld; int page; bool typed; // page = the page she typed while adding to the chain, waiting for the card

        /// <summary>Alone: whatever is plugged in.</summary>
        public PlayerControls() { everything = keys = true; }

        /// <summary>One of several. pad = null for the keyboard and mouse</summary>
        public PlayerControls(Gamepad pad) { own = pad; keys = pad == null; UsingPad = pad != null; }

        Keyboard Board => keys ? Keyboard.current : null;
        Mouse Pointer => keys ? Mouse.current : null;
        /// <summary>This person's controller. null = none</summary>
        public Gamepad Pad => everything ? Gamepad.current : own;

        /// <summary>What she has typed of the next card for the chain: null = nothing, 0 = no page yet</summary>
        public int? Typing { get; private set; }

        /// <summary>True while the last thing touched was a controller. The words on screen follow it.</summary>
        public bool UsingPad { get; private set; }

        /// <summary>0 = right-handed, 1 = arrow keys, 2 = arrow keys and the mouse buttons swapped.</summary>
        public int Lefty { get; private set; }

        public static void CaptureMouse(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        Layout Keys => Lefty > 0 ? LeftHanded : RightHanded;
        bool Pressed(params Key[] any) { Keyboard k = Board; if (k == null) { return false; } foreach (Key key in any) { if (k[key].wasPressedThisFrame) { return true; } } return false; }
        bool Held(Key[] any) { Keyboard k = Board; if (k == null) { return false; } foreach (Key key in any) { if (k[key].isPressed) { return true; } } return false; }

        public bool PartnerPressed(bool padToo) => Pressed(Keys.partner) || (padToo && Pad != null && Pad.dpad.up.wasPressedThisFrame);
        /// <summary>A tap. Holding the button down is for the players screen</summary>
        public bool PracticePressed() => Pressed(Key.P) || (Pad != null && Pad.startButton.wasReleasedThisFrame && menuHeld < 0.45f);
        public bool PlayersPressed(bool tap) => Pressed(Key.M) || (tap && Pressed(Key.P)) || (Pad != null && (tap ? Pad.startButton.wasPressedThisFrame : Pad.startButton.isPressed && menuHeld >= 0.45f && menuHeld - Time.unscaledDeltaTime < 0.45f));
        public bool CombosPressed() => Pressed(Key.C);
        public bool LeftyPressed() => Pressed(Key.L);
        public bool HelpPressed(bool padToo) => Pressed(Key.H) || (Pad != null && (Pad.leftStickButton.wasPressedThisFrame || (padToo && Pad.dpad.down.wasPressedThisFrame)));

        /// <summary>Notices which device is in use. Call once a frame, before anything asks.</summary>
        public void Watch(int lefty)
        {
            Lefty = Mathf.Clamp(lefty, 0, 2); Keyboard k = Board; Mouse m = Pointer; Gamepad g = Pad; if (g != null && (g.startButton.isPressed || g.startButton.wasReleasedThisFrame)) { menuHeld = g.startButton.wasPressedThisFrame ? 0f : menuHeld + (g.startButton.isPressed ? Time.unscaledDeltaTime : 0f); }
            if (!everything) { return; } if (g == null) { UsingPad = false; return; }
            if (g.leftStick.ReadValue().magnitude > 0.35f || g.rightStick.ReadValue().magnitude > 0.35f || g.leftTrigger.isPressed || g.rightTrigger.isPressed || Any(g)) { UsingPad = true; }
            else if ((k != null && k.anyKey.wasPressedThisFrame) || (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || (Cursor.lockState == CursorLockMode.Locked && m.delta.ReadValue().sqrMagnitude > 30f)))) { UsingPad = false; }
        }

        static bool Any(Gamepad g) => g.buttonSouth.isPressed || g.buttonEast.isPressed || g.buttonWest.isPressed || g.buttonNorth.isPressed || g.rightStickButton.isPressed || g.leftShoulder.isPressed || g.rightShoulder.isPressed || g.startButton.isPressed || g.selectButton.isPressed || g.dpad.ReadValue().sqrMagnitude > 0f;

        /// <param name="mage">true if this person plays the mage right now</param>
        public Controls Read(Sim sim, bool mage, float dt) { var c = new Controls(); Typing = null; ReadKeys(sim, mage, ref c); ReadMouse(sim, mage, ref c); ReadPad(sim, mage, dt, ref c); return c; }

        void ReadKeys(Sim sim, bool mage, ref Controls c)
        {
            if (Board == null) { return; } Layout k = Keys; bool cards = mage && sim.Magic();
            c.moveX = (Held(k.right) ? 1f : 0f) - (Held(k.left) ? 1f : 0f); c.moveY = (Held(k.up) ? 1f : 0f) - (Held(k.down) ? 1f : 0f);
            c.heavy = Pressed(k.finish); c.thrust = Pressed(k.thrust); c.thrustHeld = Held(k.thrust); c.dash = Pressed(k.dash); c.sink = Held(k.dash); c.jump = Pressed(k.jump); c.jumpHeld = Held(k.jump);
            c.foes = Pressed(k.foes); c.swap = Pressed(k.swap); if (Board.escapeKey.wasPressedThisFrame) { CaptureMouse(false); }
            int digit = Pressed(k.one) ? 1 : Pressed(k.two) ? 2 : Pressed(k.three) ? 3 : Pressed(k.four) ? 4 : Pressed(k.five) ? 5 : Pressed(k.six) ? 6 : 0;
            if (cards)
            {
                // Tapped, the key adds the card she has chosen. Held, it takes numbers: page, card, page, card...
                c.unchain = Pressed(k.unlink); c.unchainHeld = Held(k.unlink); if (Pressed(k.link)) { page = 0; typed = false; }
                if (Held(k.link)) { if (digit > 0) { typed = true; if (page > 0) { c.chainCard = digit; page = 0; } else if (digit <= Sim.Pages.Length) { c.chainPage = page = digit; } } Typing = page; return; }
                foreach (Key key in k.link) { if (Board[key].wasReleasedThisFrame && !typed) { c.chain = true; } }
            }
            if (digit > 3) { return; } if (digit > 0) { c.spell = c.card = digit; c.weapon = digit == 1 ? Sim.SWORD : digit == 2 ? Sim.BOW : Sim.SPEAR; }
        }

        void ReadMouse(Sim sim, bool mage, ref Controls c)
        {
            Mouse m = Pointer; if (m == null) { return; } ButtonControl strike = Lefty == 2 ? m.rightButton : m.leftButton, guard = Lefty == 2 ? m.leftButton : m.rightButton;
            if (Cursor.lockState != CursorLockMode.Locked) { if (m.leftButton.wasPressedThisFrame) { CaptureMouse(true); } return; }
            Vector2 d = m.delta.ReadValue() * (DegreesPerMouseCount * sim.mouse_sens); c.lookX = d.x; c.lookY = d.y; c.mouseLook = true;
            c.light = strike.wasPressedThisFrame; c.lightHeld = strike.isPressed; c.block = guard.isPressed;
            float wheel = m.scroll.ReadValue().y; if (wheel != 0f && mage && sim.Magic()) { c.cardStep = wheel < 0f ? 1 : -1; } else if (wheel != 0f) { c.spell = (sim.spell + (wheel < 0f ? 1 : Sim.SPELLS - 1)) % Sim.SPELLS + 1; }
        }

        // Left trigger guards, right trigger strikes, whatever is in his hands, so the right thumb can stay on the camera. The shoulders change weapon or spell.
        void ReadPad(Sim sim, bool mage, float dt, ref Controls c)
        {
            Gamepad g = Pad; if (g == null || !g.added) { return; } c.pad = UsingPad; bool deadly = !mage && sim.doomer != null, cards = mage && sim.Magic(), blade = cards || (!mage && sim.weapon != Sim.BOW);
            Vector2 move = DeadZone(g.leftStick.ReadUnprocessedValue()), look = DeadZone(g.rightStick.ReadUnprocessedValue());
            if (deadly) { move = OneWay(move); } // one way or another, never in between
            if (move.sqrMagnitude > 0f) { c.moveX = move.x; c.moveY = move.y; }
            if (look.sqrMagnitude > 0f) { c.lookX += look.x * look.magnitude * sim.stick_sens * dt; c.lookY += look.y * look.magnitude * sim.stick_sens * (deadly ? 1f : 0.6f) * dt; c.mouseLook = false; }
            ButtonControl guard = g.leftTrigger, strike = g.rightTrigger, dash = g.buttonWest, thrust = g.buttonEast, aim = g.rightStickButton; // the stick can be held down and still aim

            c.light |= strike.wasPressedThisFrame; c.lightHeld |= strike.isPressed; c.block |= guard.isPressed; c.swap |= g.selectButton.wasPressedThisFrame; if (cards && Linking(g, sim, ref c)) { return; }
            c.heavy |= g.buttonNorth.wasPressedThisFrame;
            c.thrust |= blade && (thrust.wasPressedThisFrame || aim.wasPressedThisFrame); c.thrustHeld |= blade && (thrust.isPressed || aim.isPressed);
            c.dash |= dash.wasPressedThisFrame; c.sink |= dash.isPressed; c.jump |= g.buttonSouth.wasPressedThisFrame; c.jumpHeld |= g.buttonSouth.isPressed;
            c.foes |= g.dpad.down.wasPressedThisFrame && (!sim.Fighting() || sim.Testing()) && !cards;
            if (cards)
            {
                // Left and right turn the page, up and down go through the cards on it
                if (g.dpad.left.wasPressedThisFrame) { c.card = (sim.spell + Sim.Pages.Length - 1) % Sim.Pages.Length + 1; } if (g.dpad.right.wasPressedThisFrame) { c.card = (sim.spell + 1) % Sim.Pages.Length + 1; }
                if (g.dpad.down.wasPressedThisFrame) { c.cardOn = 1; } if (g.dpad.up.wasPressedThisFrame) { c.cardOn = -1; } return;
            }

            int step = (g.rightShoulder.wasPressedThisFrame || g.dpad.right.wasPressedThisFrame ? 1 : 0) - (g.leftShoulder.wasPressedThisFrame || g.dpad.left.wasPressedThisFrame ? 1 : 0); if (step == 0) { return; }
            if (mage) { c.spell = (sim.spell + step + Sim.SPELLS) % Sim.SPELLS + 1; } else { c.weapon = (sim.weapon - 1 + step + Sim.WEAPONS) % Sim.WEAPONS + 1; }
        }

        // The right shoulder adds the chosen card to the chain. Held down, the four buttons and then the triggers are the cards on the page. The left one takes cards off again
        bool Linking(Gamepad g, Sim sim, ref Controls c)
        {
            c.unchain |= g.leftShoulder.wasPressedThisFrame; c.unchainHeld |= g.leftShoulder.isPressed; if (g.rightShoulder.wasPressedThisFrame) { typed = false; } if (g.rightShoulder.wasReleasedThisFrame && !typed) { c.chain = true; } if (!g.rightShoulder.isPressed) { return false; } c.light = c.lightHeld = c.block = false;
            int card = g.buttonWest.wasPressedThisFrame ? 1 : g.buttonNorth.wasPressedThisFrame ? 2 : g.buttonEast.wasPressedThisFrame ? 3 : g.buttonSouth.wasPressedThisFrame ? 4 : g.leftTrigger.wasPressedThisFrame ? 5 : g.rightTrigger.wasPressedThisFrame ? 6 : 0, pages = Sim.Pages.Length; if (card > 0) { c.chainCard = card; typed = true; }
            if (g.dpad.left.wasPressedThisFrame) { c.chainPage = (sim.spell + pages - 1) % pages + 1; typed = true; } if (g.dpad.right.wasPressedThisFrame) { c.chainPage = (sim.spell + 1) % pages + 1; typed = true; } if (g.dpad.down.wasPressedThisFrame) { c.cardOn = 1; } if (g.dpad.up.wasPressedThisFrame) { c.cardOn = -1; } Typing = sim.spell + 1; return true;
        }

        static Vector2 OneWay(Vector2 v) => v.magnitude < 0.6f ? Vector2.zero : Mathf.Abs(v.x) > Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0f) : new Vector2(0f, Mathf.Sign(v.y));

        static Vector2 DeadZone(Vector2 v)
        {
            float m = v.magnitude;
            return m < 0.15f ? Vector2.zero : v / m * Mathf.Clamp01((m - 0.15f) / 0.8f);
        }
    }
}
